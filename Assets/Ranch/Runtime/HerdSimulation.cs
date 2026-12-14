using System.Collections.Generic;
using UnityEngine;

namespace BorderCollieRanch
{
    public enum DogMode { Follow, Run, Stay, Herd }
    public enum CropRaidStage { Idle, Approaching, Eating, Chasing, Retreating, Done }

    public sealed class HerdSimulation
    {
        public const float Step = 1f / 60f;
        const float ActorRadius = .24f;
        const float SheepRadius = .23f;
        const float DriveSeconds = 6.2f;
        const float CropBiteSeconds = 1.2f;
        public const float CropRaidEatingSeconds = 3.4f;
        public const float UnassistedReturnSpeed = 1.35f;
        int cropRaidDay, lastRaiderId;
        float cropRaidFeeding;
        int cropRaidPlant = -1;
        float time;
        bool groupLeaving;
        public bool InHouse { get; private set; }
        public bool DogIndoors { get; private set; }
        float dogRepath;
        Vector2 dogWaypoint;
        float herdRetarget;
        float returnDogBlocked;
        Sheep leader;

        public RanchSession Session { get; }
        public RanchConfig Config { get; }
        public Vector2 Player { get; private set; }
        public Vector2 Dog { get; private set; }
        public Vector2 DogTarget { get; private set; }
        public Vector2 PlayerMotion { get; private set; }
        public Vector2 DogMotion { get; private set; }
        public DogMode DogMode { get; private set; }
        public bool DogIsDriving { get; private set; }
        public bool AwaitingReturnDog { get; private set; }
        public float PlayerFacing { get; private set; } = 1;
        public float DogFacing { get; private set; } = 1;
        public CropRaidStage RaidStage { get; private set; }
        public Sheep CropRaider { get; private set; }
        public bool DogChasingRaider => CropRaider != null && RaidStage is (CropRaidStage.Chasing or CropRaidStage.Retreating);
        public bool DogGuardingField => DogMode is (DogMode.Run or DogMode.Stay) && RanchMap.NearField(DogTarget) && RanchMap.NearField(Dog);
        bool CropRaidActive => CropRaider != null && RaidStage is not (CropRaidStage.Idle or CropRaidStage.Done);

        public HerdSimulation(RanchConfig config, RanchSave save = null)
        {
            Config = config;
            Session = new RanchSession(config, save?.Session);
            ResetPositions();
            if (save == null)
                return;
            Player = save.Player;
            Dog = save.Dog;
            DogTarget = save.DogTarget;
            DogMode = save.DogMode;
            AwaitingReturnDog = save.AwaitingReturnDog && save.DogMode == DogMode.Herd && Session.CanStartReturn;
            PlayerFacing = save.PlayerFacing;
            DogFacing = save.DogFacing;
            time = save.Time;
            if (!Session.HillUnlocked)
            {
                // Early saves allowed free walking across the northern boundary.
                Player = RanchMap.BelowHill(Player);
                Dog = RanchMap.BelowHill(Dog);
                DogTarget = RanchMap.BelowHill(DogTarget);
                foreach (var sheep in Session.Flock) sheep.Position = RanchMap.BelowHill(sheep.Position);
            }
            RestoreCropRaid(save);
            if (save.Indoors) EnterHouse(save.DogStayedOutside);
        }

        public RanchSave Capture() => new()
        {
            Indoors = InHouse, DogStayedOutside = InHouse && !DogIndoors,
            Session = Session.Capture(), Player = Player, Dog = Dog, DogTarget = DogTarget, DogMode = DogMode,
            PlayerFacing = PlayerFacing, DogFacing = DogFacing, Time = time,
            CropRaidDay = cropRaidDay, CropRaiderId = lastRaiderId, CropRaidFeeding = cropRaidFeeding, CropRaidStage = RaidStage,
            AwaitingReturnDog = AwaitingReturnDog
        };

        public void ResetPositions()
        {
            Player = RanchMap.PlayerStart;
            Dog = RanchMap.DogStart;
            DogMode = DogMode.Follow;
            AwaitingReturnDog = false;
            dogRepath = 0;
            herdRetarget = 0;
            CropRaider = null;
            RaidStage = CropRaidStage.Idle;
            cropRaidFeeding = 0f;
            cropRaidPlant = -1;
            PlayerMotion = DogMotion = Vector2.zero;
        }

        public bool SendDog(Vector2 target)
        {
            if (!RanchMap.Walkable(target, ActorRadius, Session, false) ||
                !Session.Energy.TrySpendDog(Session.ActiveDog, RanchEnergy.SendDogCost))
                return false;
            DogTarget = target;
            DogMode = DogMode.Run;
            AwaitingReturnDog = false;
            dogRepath = 0;
            return true;
        }

        public void RecallDog()
        {
            DogMode = DogMode.Follow;
            AwaitingReturnDog = false;
            dogRepath = 0;
        }

        internal void FinishHerding()
        {
            if (!InHouse)
            {
                RecallDog();
                return;
            }
            DogMode = DogMode.Stay;
            DogTarget = Dog;
            AwaitingReturnDog = false;
            dogRepath = 0f;
        }

        internal void EnterHouse(bool stayedOutside = false)
        {
            if (InHouse) return;
            InHouse = true;
            DogIndoors = !stayedOutside && DogMode == DogMode.Follow && !DogChasingRaider;
            PlayerMotion = Vector2.zero;
            if (DogIndoors) DogMotion = Vector2.zero;
        }

        public void ReturnFromInterior(Vector2 doorstep)
        {
            Player = doorstep;
            PlayerMotion = Vector2.zero;
            bool workingOutside = InHouse && !DogIndoors;
            InHouse = DogIndoors = false;
            if (workingOutside) return;
            RecallDog();
            Dog = Player + new Vector2(.62f, 0f);
            DogTarget = Dog;
            PlayerMotion = DogMotion = Vector2.zero;
        }

        public bool StartGuidedReturn()
        {
            if (!Session.CanStartReturn)
                return false;
            if (Session.HomeCount == Session.Flock.Count)
                return Session.StartReturn();
            if (!TryHerdTarget(out Vector2 target, headingHome: true))
                return false;
            if (!Session.Energy.TrySpendDog(Session.ActiveDog, RanchEnergy.ReturnCost))
                return false;
            DogMode = DogMode.Herd;
            DogTarget = target;
            AwaitingReturnDog = true;
            herdRetarget = dogRepath = 0f;
            returnDogBlocked = 0f;
            foreach (Sheep sheep in Session.Flock)
                sheep.Velocity = Vector2.zero;
            return true;
        }

        public bool ToggleHerding()
        {
            if (DogMode == DogMode.Herd)
            {
                RecallDog();
                return true;
            }
            if (!Session.Energy.TrySpendDog(Session.ActiveDog, RanchEnergy.HerdCost))
                return false;
            DogMode = DogMode.Herd;
            DogTarget = Dog;
            herdRetarget = dogRepath = 0f;
            return true;
        }

        public void Tick(Vector2 move, float dt, Sheep heldSheep = null)
        {
            time += dt;
            Session.GrowCrops(dt);
            Player = RanchMap.ClearClosedGate(Player, ActorRadius, Session);
            Vector2 before = Player;
            move = Vector2.ClampMagnitude(move, 1);
            Player = RanchMap.Move(Player, move * (5.65f * dt), ActorRadius, Session, false);
            PlayerMotion = (Player - before) / dt;
            if (Mathf.Abs(move.x) > .05f)
                PlayerFacing = Mathf.Sign(move.x);

            DogIsDriving = false;
            UpdateCropRaid();
            if (!DogIndoors) UpdateDog(dt);
            groupLeaving = false;
            leader = null;
            foreach (Sheep sheep in Session.Flock)
            {
                if (sheep.Breed == SheepBreed.Leader)
                    leader = sheep;
                if (sheep.Position.x > RanchMap.PenEast + .9f && (sheep.DriveTime > 0 || sheep.Position.x > RanchMap.WestBank))
                    groupLeaving = true;
            }
            foreach (Sheep sheep in Session.Flock)
                if (AwaitingReturnDog && (InHouse || (sheep.Position - Player).sqrMagnitude > 1.4f * 1.4f))
                {
                    sheep.Velocity = Vector2.zero;
                    sheep.Eating = sheep.EatingCrop = false;
                    sheep.Resting = true;
                }
                else if (sheep != heldSheep)
                    UpdateSheep(sheep, dt);
                else
                    sheep.Velocity = Vector2.zero;
            foreach (Sheep sheep in Session.Flock)
                Session.ObserveSheep(sheep);
        }

        void UpdateDog(float dt)
        {
            bool chasing = DogChasingRaider;
            if (DogMode == DogMode.Herd && !AwaitingReturnDog && !chasing)
            {
                herdRetarget -= dt;
                if (herdRetarget <= 0f)
                {
                    herdRetarget = .27f;
                    if (TryHerdTarget(out Vector2 herdTarget))
                        DogTarget = herdTarget;
                    else
                        FinishHerding();
                }
            }
            Vector2 clearDog = RanchMap.ClearClosedGate(Dog, ActorRadius, Session);
            Vector2 clearTarget = RanchMap.ClearClosedGate(DogTarget, ActorRadius, Session);
            if (clearDog != Dog || clearTarget != DogTarget)
            {
                Dog = clearDog;
                DogTarget = clearTarget;
                dogRepath = 0f;
            }
            Vector2 target = chasing ? RaidDogPosition(CropRaider.Position) : DogMode == DogMode.Follow ? Player : DogTarget;
            float distance = Vector2.Distance(Dog, target);
            Vector2 before = Dog;
            if (!chasing && DogMode == DogMode.Run && distance < .12f)
                DogMode = DogMode.Stay;

            if (chasing ? distance > .15f : DogMode == DogMode.Run || DogMode == DogMode.Herd && distance > .16f ||
                DogMode == DogMode.Follow && distance > 1.05f)
            {
                dogRepath -= dt;
                if (dogRepath <= 0 || (Dog - dogWaypoint).sqrMagnitude < .0025f)
                {
                    dogWaypoint = RanchMap.DogWaypoint(Dog, target, Session);
                    dogRepath = .14f;
                }
                Vector2 direction = dogWaypoint - Dog;
                float speed = RanchDog.For(Session.ActiveDog).Speed;
                if (!chasing && DogMode == DogMode.Follow)
                    speed *= .7353f;
                Dog = RanchMap.Move(Dog, Vector2.ClampMagnitude(direction, speed * dt), ActorRadius, Session, false);
            }

            DogMotion = (Dog - before) / dt;
            if (Mathf.Abs(DogMotion.x) > .1f)
                DogFacing = Mathf.Sign(DogMotion.x);
            if (AwaitingReturnDog)
            {
                if ((Dog - DogTarget).sqrMagnitude <= .18f * .18f)
                {
                    AwaitingReturnDog = false;
                    Session.StartReturn();
                }
                else
                {
                    returnDogBlocked = (Dog - before).sqrMagnitude < .000004f ? returnDogBlocked + dt : 0f;
                    if (returnDogBlocked > 1.2f)
                        FinishHerding();
                }
            }
        }

        bool TryHerdTarget(out Vector2 target, bool headingHome = false)
        {
            bool outbound = !headingHome && Session.Phase == DayPhase.Outbound;
            bool returning = headingHome || Session.Phase == DayPhase.Returning;
            target = Dog;
            if (!outbound && !returning)
            {
                Vector2 center = Vector2.zero;
                foreach (Sheep sheep in Session.Flock)
                    center += sheep.Position;
                center /= Session.Flock.Count;
                float angle = time * 1.3f;
                target = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 1.65f;
                target.x = Mathf.Clamp(target.x, RanchMap.PenWest(Session.Expanded) + .46f, RanchMap.PenEast - .46f);
                target.y = Mathf.Clamp(target.y, RanchMap.PenSouth + .46f, RanchMap.PenNorth - .46f);
                return true;
            }
            Sheep trailing = null;
            float progress = float.PositiveInfinity;
            foreach (Sheep sheep in Session.Flock)
            {
                if (outbound && (sheep == CropRaider && CropRaidActive || sheep.GrazedToday || Session.AtGrazingGround(sheep.Position) ||
                    sheep.GrazingPatch >= 0 && RanchMap.Pasture.Contains(sheep.Position)) ||
                    returning && RanchMap.InPen(sheep.Position, Session.Expanded))
                    continue;
                float position = outbound ? sheep.Position.x : -sheep.Position.x;
                if (position < progress)
                {
                    progress = position;
                    trailing = sheep;
                }
            }
            if (trailing == null)
                return false;

            Vector2 forward = Route(trailing, outbound, returning);
            Vector2 side = new(-forward.y, forward.x);
            Vector2 behind = trailing.Position - forward * 1.55f;
            if (returning)
            {
                behind.x = Mathf.Clamp(behind.x, .66f, RanchMap.Width - .66f);
                behind.y = Mathf.Clamp(behind.y, .66f, RanchMap.Height - .66f);
            }
            if (RanchMap.Walkable(behind, ActorRadius, Session, false))
                target = behind;
            else if (RanchMap.Walkable(behind + side * .75f, ActorRadius, Session, false))
                target = behind + side * .75f;
            else if (RanchMap.Walkable(behind - side * .75f, ActorRadius, Session, false))
                target = behind - side * .75f;
            else
                target = trailing.Position - forward * .7f;
            return RanchMap.Walkable(target, ActorRadius, Session, false);
        }

        Vector2 Pressure(Vector2 position, Vector2 source, Vector2 sourceMotion, float range)
        {
            Vector2 away = position - source;
            float distance = away.magnitude;
            if (distance >= range || !RanchMap.DirectPath(source, position, Session, 0f))
                return Vector2.zero;
            if (distance <= .001f)
                return sourceMotion.sqrMagnitude > .01f ? sourceMotion.normalized : Vector2.up;
            return away / distance * (1f - distance / range);
        }

        void UpdateSheep(Sheep sheep, float dt)
        {
            sheep.MaturityGlow = Mathf.Max(0f, sheep.MaturityGlow - dt);
            if (sheep == CropRaider && CropRaidActive)
            {
                UpdateRaider(sheep, dt);
                return;
            }
            sheep.EatingCrop = false;
            Vector2 pos = sheep.Position;
            bool outbound = Session.Phase == DayPhase.Outbound;
            bool returning = Session.Phase == DayPhase.Returning;
            bool inPen = RanchMap.InPen(pos, Session.Expanded);
            bool inPasture = RanchMap.Pasture.Contains(pos);
            bool inField = RanchMap.Field.Contains(pos);
            bool outOfPasture = !Session.AtGrazingGround(pos) || pos.x < 23.6f;

            RanchDog breed = RanchDog.For(Session.ActiveDog);
            float dogRange = DogMode == DogMode.Follow ? breed.Range * .78f : breed.Range;
            Vector2 playerPressure = InHouse ? Vector2.zero : Pressure(pos, Player, PlayerMotion, 3.35f);
            Vector2 dogPressure = DogIndoors ? Vector2.zero : Pressure(pos, Dog, DogMotion, dogRange);
            if (!AwaitingReturnDog && !DogChasingRaider && dogPressure.sqrMagnitude > .12f)
                DogIsDriving = true;
            Vector2 playerForce = playerPressure * 3.1f;
            Vector2 dogForce = dogPressure * breed.Drive;
            Vector2 repel = playerForce + dogForce;
            float strongestForceSquared = Mathf.Max(playerForce.sqrMagnitude, dogForce.sqrMagnitude);
            if (repel.sqrMagnitude <= .09f && strongestForceSquared > .09f)
            {
                // When the two forces cancel, step sideways between the herders.
                Vector2 side = new(-playerPressure.y, playerPressure.x);
                if (Vector2.Dot(side, sheep.Velocity) < 0f)
                    side = -side;
                repel = side.normalized * Mathf.Sqrt(strongestForceSquared);
            }
            bool pushed = repel.sqrMagnitude > .09f;
            Vector2 separation = Vector2.zero;
            Vector2 neighbours = Vector2.zero;
            int nearby = 0;
            foreach (Sheep other in Session.Flock)
            {
                if (other == sheep)
                    continue;
                Vector2 delta = other.Position - pos;
                float dist = delta.magnitude;
                if (dist > .001f && dist < .66f)
                    separation -= delta / dist * (1f - dist / .66f);
                if (dist < 2.9f && !(other == CropRaider && CropRaidActive))
                {
                    neighbours += other.Position;
                    nearby++;
                }
            }

            if (pushed)
                sheep.PanicTime = .9f;
            else
                sheep.PanicTime = Mathf.Max(0f, sheep.PanicTime - dt);

            bool calmInPasture = outbound && inPasture && !pushed && sheep.PanicTime == 0f &&
                (Session.AtGrazingGround(pos) || sheep.GrazingPatch >= 0 || sheep.GrazedToday);
            if (calmInPasture && !sheep.GrazedToday && !Session.GrazablePatch(sheep.GrazingPatch))
                sheep.GrazingPatch = Session.ChooseGrass(sheep);
            bool onChosenPatch = sheep.GrazingPatch >= 0 && RanchMap.GrassPatchAt(pos) == sheep.GrazingPatch;
            bool fed = calmInPasture && onChosenPatch && !sheep.GrazedToday && Session.GrazePasture(sheep, dt);
            sheep.Eating = fed && !sheep.GrazedToday;
            sheep.Resting = calmInPasture && sheep.GrazedToday;
            bool seekingGrass = calmInPasture && sheep.GrazingPatch >= 0 && !sheep.GrazedToday && !fed;

            bool flowing = outbound && outOfPasture || returning && !inPen;
            Vector2 route = Route(sheep, outbound, returning);
            bool followingThroughGate = outbound && groupLeaving && inPen;
            bool behindFlock = inPen && outbound &&
                (playerPressure.x > .09f || dogPressure.x > .09f);
            if (flowing && (followingThroughGate || Vector2.Dot(repel, route) > .16f || behindFlock))
                sheep.DriveTime = DriveSeconds;
            else
                sheep.DriveTime = Mathf.Max(0f, sheep.DriveTime - dt);

            Vector2 desired = separation * 2.0f;
            if (sheep.Eating || sheep.Resting)
                desired *= .3f;
            else if (seekingGrass)
                desired = desired * .34f + (RanchMap.GrassPatchPosition(sheep.GrazingPatch) - pos).normalized * 1.68f;
            else
            {
                desired += repel;
                bool crossingBridge = outbound && pos.x > RanchMap.WestBank - .18f &&
                    pos.x < RanchMap.EastBank + 1.38f;
                if (flowing && (sheep.DriveTime > 0f || crossingBridge))
                {
                    bool corridor = Mathf.Abs(pos.x - RanchMap.PenEast) < 1.4f ||
                        pos.x > RanchMap.WestBank - 2f && pos.x < RanchMap.EastBank + 1.65f;
                    desired += route * (corridor ? 2.5f : 2.05f);
                    if (sheep == leader && outbound && !corridor)
                        desired += route * .38f;
                }
                else if (outbound && groupLeaving && pos.x < RanchMap.PenEast + .45f &&
                    pos.y > RanchMap.PenSouth && pos.y < RanchMap.PenNorth)
                    desired += route * 1.5f;
                else if (returning && !inPen)
                    desired += route * UnassistedReturnSpeed;

                if (!pushed && nearby > 0 && !inField)
                {
                    Vector2 group = neighbours / nearby - pos;
                    if (group.sqrMagnitude > .8f)
                        desired += Vector2.ClampMagnitude(group, 1f) * (flowing ? .42f : .25f);
                }

                if (flowing && leader != null && leader != sheep && !inField &&
                    RanchMap.InPen(leader.Position, Session.Expanded) == inPen &&
                    (leader.Position.x > RanchMap.EastBank) == (pos.x > RanchMap.EastBank))
                {
                    Vector2 towardLeader = leader.Position - pos;
                    if (towardLeader.sqrMagnitude > .9f && towardLeader.sqrMagnitude < 23f && Vector2.Dot(towardLeader, route) > .2f)
                        desired += towardLeader.normalized * .72f;
                }

                if (inField && desired.sqrMagnitude < .48f)
                    desired += new Vector2(outbound ? .85f : -.85f, -.46f);

                if (inPasture && !pushed && sheep.DriveTime <= 0f)
                    desired += (new Vector2(26.4f, RanchMap.Lane) - pos).normalized * .22f;

                if (returning && inPen && pos.x > 8f)
                    desired += Vector2.left * 1.35f + new Vector2(0f, LaneOffset(sheep.Id) * .22f);
            }

            if (outbound && flowing && (sheep.DriveTime > 0f || groupLeaving) &&
                pos.x >= RanchMap.PenEast - 1.45f && pos.x < RanchMap.PenEast + .95f &&
                pos.y > RanchMap.PenSouth && pos.y < RanchMap.PenNorth)
            {
                desired = ThroughPassage(sheep, separation * 2f + repel, RanchMap.PenEast - SheepRadius - .06f, 1f);
            }
            else if (outbound && pos.x > RanchMap.WestBank - 1.6f && pos.x < RanchMap.EastBank + .75f &&
                (sheep.DriveTime > 0f || pos.x >= RanchMap.WestBank - .18f))
            {
                desired = ThroughPassage(sheep, separation * 2f + repel, RanchMap.WestBank - SheepRadius, 1f);
            }
            else if (returning && pos.x > RanchMap.WestBank - .65f && pos.x <= RanchMap.EastBank + 1.3f)
            {
                sheep.DriveTime = DriveSeconds;
                desired = ThroughPassage(sheep, separation * 2f + repel, RanchMap.EastBank + SheepRadius, -1f);
            }
            else if (returning && !inPen && pos.x > RanchMap.PenEast - .52f && pos.x <= RanchMap.PenEast + 1.2f)
            {
                sheep.DriveTime = DriveSeconds;
                desired = ThroughPassage(sheep, separation * 2f + repel, RanchMap.PenEast + SheepRadius + .06f, -1f);
            }

            bool penIdle = inPen && (Session.Phase == DayPhase.Completed ||
                !pushed && (Session.Phase is DayPhase.Morning or DayPhase.Evening ||
                    returning && pos.x < RanchMap.PenEast - 1.18f));
            if (penIdle)
                desired = PenIdleMotion(sheep, separation, dt);
            else
            {
                sheep.PenPose = PenIdle.None;
                sheep.PenIdleRemaining = 0f;
                if (Session.Phase is DayPhase.Morning or DayPhase.Evening)
                    desired = separation * 1.3f + repel * .82f;
            }

            float speedLimit = 3.25f;
            if (returning && !inPen)
            {
                bool dogGuiding = DogMode == DogMode.Herd && (Dog - pos).sqrMagnitude < 6f * 6f ||
                    dogPressure.sqrMagnitude > .025f;
                if (dogGuiding)
                {
                    speedLimit = Mathf.Clamp(2.25f + breed.Drive * .29f, 2.9f, 3.6f);
                    desired += route * .53f;
                }
                else
                    speedLimit = playerPressure.sqrMagnitude > .025f ? 2.25f : UnassistedReturnSpeed;
            }
            // At close range steering towards a gate, the dog or a wall can cancel player pressure.
            if (playerPressure.sqrMagnitude > .36f && Session.Phase != DayPhase.Completed)
            {
                Vector2 away = playerPressure.normalized;
                float clearance = Vector2.Dot(desired, away);
                if (clearance < 1.7f) desired += away * (1.7f - clearance);
                if (!RanchMap.Walkable(pos + desired.normalized * .16f, SheepRadius, Session, true))
                {
                    Vector2 side = new(-away.y, away.x);
                    if (Vector2.Dot(side, sheep.Velocity) < 0) side = -side;
                    if (!RanchMap.Walkable(pos + side * .15f, SheepRadius, Session, true)) side = -side;
                    desired = side * 1.85f;
                }
            }
            MoveSheep(sheep, desired, speedLimit, dt);
        }

        void MoveSheep(Sheep sheep, Vector2 desired, float speedLimit, float dt)
        {
            Vector2 pos = sheep.Position;
            sheep.Velocity = Vector2.ClampMagnitude(Vector2.MoveTowards(sheep.Velocity, desired, dt * 13f), speedLimit);
            sheep.Position = RanchMap.Move(pos, sheep.Velocity * dt, SheepRadius, Session, true);
            sheep.Velocity = (sheep.Position - pos) / dt;
            if (Mathf.Abs(sheep.Velocity.x) > .42f)
                sheep.Facing = Mathf.Sign(sheep.Velocity.x);
        }

        Vector2 PenIdleMotion(Sheep sheep, Vector2 separation, float dt)
        {
            Vector2 pos = sheep.Position;
            float west = RanchMap.PenWest(Session.Expanded) + .62f;
            float east = RanchMap.PenEast - .9f;
            float south = RanchMap.PenSouth + .6f;
            float north = RanchMap.PenNorth - .7f;
            if (sheep.PenIdleRemaining <= 0f)
            {
                int turn = sheep.PenIdleTurn++;
                sheep.PenPose = (PenIdle)(1 + (sheep.Id + turn) % 3);
                sheep.PenIdleRemaining = 2.7f + Mathf.Repeat(sheep.Id * .47f + turn * .69f, 2.2f);
                if (sheep.PenPose == PenIdle.Wandering)
                {
                    float angle = sheep.Id * 2.39f + turn * 1.17f;
                    Vector2 dest = pos + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 1.95f;
                    sheep.PenDestination = new Vector2(Mathf.Clamp(dest.x, west, east), Mathf.Clamp(dest.y, south, north));
                }
            }
            sheep.PenIdleRemaining -= dt;
            Vector2 safe = new(Mathf.Clamp(pos.x, west, east), Mathf.Clamp(pos.y, south, north));
            if ((safe - pos).sqrMagnitude > .12f)
            {
                sheep.PenPose = PenIdle.Wandering;
                sheep.PenDestination = safe;
            }
            if (sheep.PenPose == PenIdle.Wandering)
                return Vector2.ClampMagnitude((sheep.PenDestination - pos) * 1.4f, .72f) + separation * .45f;
            return Vector2.zero;
        }

        static Vector2 ThroughPassage(Sheep sheep, Vector2 pressure, float entrance, float direction)
        {
            Vector2 pos = sheep.Position;
            float lane = RanchMap.Lane + LaneOffset(sheep.Id);
            float lateral = Mathf.Clamp((lane - pos.y) * 3.2f, -2.5f, 2.5f) +
                Mathf.Clamp(pressure.y * .16f, -.36f, .36f);

            // Line up along the fence or bank until the sheep can fit in the opening.
            const float safeHalfWidth = RanchMap.BridgeHalf - SheepRadius - .24f;
            bool outsideEntrance = (pos.x - entrance) * direction <= 0f &&
                Mathf.Abs(pos.y - RanchMap.Lane) > safeHalfWidth;
            float forward = outsideEntrance ? 0f : direction * 2.35f + Mathf.Clamp(pressure.x * .2f, -.6f, .6f);
            return new Vector2(forward, lateral);
        }

        void RestoreCropRaid(RanchSave save)
        {
            cropRaidDay = save.CropRaidDay;
            lastRaiderId = save.CropRaiderId;
            if (Session.Day == 1 && cropRaidDay == 0 && (save.StrayStarted || save.StrayReachedField || save.StrayReleased))
            {
                cropRaidDay = 1;
                lastRaiderId = 6;
                RaidStage = save.StrayReleased ? CropRaidStage.Done : save.StrayReachedField ? CropRaidStage.Eating : CropRaidStage.Approaching;
            }
            else if (cropRaidDay == Session.Day && System.Enum.IsDefined(typeof(CropRaidStage), save.CropRaidStage))
            {
                RaidStage = save.CropRaidStage;
                cropRaidFeeding = Mathf.Clamp(save.CropRaidFeeding, 0f, CropRaidEatingSeconds);
            }
            if (cropRaidDay != Session.Day)
                return;
            foreach (Sheep sheep in Session.Flock)
                if (sheep.Id == lastRaiderId)
                    CropRaider = sheep;
            if (Session.Phase != DayPhase.Outbound || CropRaider == null || AwaitingReturnDog)
                RaidStage = CropRaidStage.Done;
        }

        void UpdateCropRaid()
        {
            if (cropRaidDay == Session.Day)
            {
                if (CropRaidActive && (Session.Phase != DayPhase.Outbound || AwaitingReturnDog))
                    EndCropRaid();
                return;
            }
            if (Session.Phase != DayPhase.Outbound || Session.CropPlantsRemaining == 0 || AwaitingReturnDog)
                return;

            var candidates = new List<Sheep>(Session.Flock.Count);
            foreach (Sheep sheep in Session.Flock)
                if (!sheep.GrazedToday && sheep.Position.x < RanchMap.WestBank - .36f)
                    candidates.Add(sheep);
            if (candidates.Count == 0)
                return;
            if (candidates.Count > 1)
                candidates.RemoveAll(sheep => sheep.Breed == SheepBreed.Leader);
            if (candidates.Count > 1)
                candidates.RemoveAll(sheep => sheep.Id == lastRaiderId);

            int seed = Session.Day;
            foreach (char character in Session.SeasonId)
                seed = unchecked(seed * 31 + character);
            CropRaider = candidates[new System.Random(seed).Next(candidates.Count)];
            lastRaiderId = CropRaider.Id;
            cropRaidDay = Session.Day;
            cropRaidFeeding = 0f;
            cropRaidPlant = -1;
            CropRaider.CropBiteProgress = 0f;
            RaidStage = CropRaidStage.Approaching;
        }

        static Vector2 RaidDogPosition(Vector2 sheepPosition) => sheepPosition + Vector2.up * 1.45f;

        void UpdateRaider(Sheep sheep, float dt)
        {
            sheep.Eating = sheep.Resting = sheep.EatingCrop = false;
            sheep.PenPose = PenIdle.None;
            Vector2 pos = sheep.Position;
            Vector2 desired = Vector2.zero;
            if (!InHouse && RaidStage == CropRaidStage.Eating && (Player - pos).sqrMagnitude < 1.4f * 1.4f)
            {
                EndCropRaid();
                MoveSheep(sheep, Pressure(pos, Player, PlayerMotion, 3.35f) * 3, 2.45f, dt);
                return;
            }
            if (RaidStage is (CropRaidStage.Approaching or CropRaidStage.Eating) && DogGuardingField && RanchMap.NearField(pos))
                SendDogAfterRaider();
            if (RaidStage is CropRaidStage.Approaching or CropRaidStage.Eating)
            {
                if (cropRaidPlant < 0 || !Session.HasCropPlant(cropRaidPlant))
                    cropRaidPlant = Session.ClosestCropPlant(pos);
                if (cropRaidPlant < 0)
                {
                    if (RaidStage == CropRaidStage.Approaching)
                        EndCropRaid();
                    else
                        cropRaidFeeding += dt;
                }
                else
                {
                    Vector2 crop = RanchMap.CropPlantPosition(cropRaidPlant);
                    if ((crop - pos).sqrMagnitude <= .26f * .26f)
                    {
                        RaidStage = CropRaidStage.Eating;
                        sheep.EatingCrop = true;
                        cropRaidFeeding += dt;
                        sheep.CropBiteProgress += dt;
                        if (sheep.CropBiteProgress >= CropBiteSeconds)
                        {
                            Session.EatCropPlant(cropRaidPlant);
                            sheep.CropBiteProgress -= CropBiteSeconds;
                            cropRaidPlant = -1;
                        }
                    }
                    else
                    {
                        Vector2 target = crop;
                        if (pos.x < RanchMap.PenEast + .68f && pos.y > RanchMap.PenSouth && pos.y < RanchMap.PenNorth)
                            target = new Vector2(Mathf.Abs(pos.y - RanchMap.Lane) > .58f && pos.x < RanchMap.PenEast - .34f ? 8.65f : 10.34f,
                                RanchMap.Lane);
                        desired = Vector2.ClampMagnitude((target - pos) * 4f, 1.95f);
                    }
                }
                if (RaidStage == CropRaidStage.Eating && cropRaidFeeding >= CropRaidEatingSeconds)
                {
                    if (!DogIndoors && Session.Energy.TrySpendDog(Session.ActiveDog, RanchEnergy.ChaseCost))
                        SendDogAfterRaider();
                    else
                        EndCropRaid();
                }
            }
            else if (RaidStage == CropRaidStage.Chasing && (Dog - RaidDogPosition(pos)).sqrMagnitude <= .42f * .42f)
                RaidStage = CropRaidStage.Retreating;
            if (RaidStage == CropRaidStage.Retreating)
            {
                DogIsDriving = true;
                desired = new Vector2(.55f, -2.15f);
                if (pos.y <= 13.3f)
                {
                    Session.MarkStrayRecovered();
                    EndCropRaid();
                    desired = Route(sheep, true, false) * 2.1f;
                }
            }
            MoveSheep(sheep, desired, 2.45f, dt);
        }

        void SendDogAfterRaider()
        {
            RaidStage = CropRaidStage.Chasing;
            dogRepath = 0f;
        }

        void EndCropRaid()
        {
            if (DogChasingRaider && DogMode == DogMode.Stay && (Dog - DogTarget).sqrMagnitude > .12f * .12f)
                DogMode = DogMode.Run;
            RaidStage = CropRaidStage.Done;
            CropRaider.EatingCrop = false;
            CropRaider.DriveTime = DriveSeconds;
            dogRepath = herdRetarget = 0f;
        }

        static float LaneOffset(int id) => ((id * 7) % 5 - 2) * .22f;

        Vector2 Route(Sheep sheep, bool outbound, bool returning)
        {
            Vector2 pos = sheep.Position;
            float lane = RanchMap.Lane + LaneOffset(sheep.Id);
            Vector2 target;
            if (outbound)
            {
                if (pos.x < 9.8f)
                    target = new Vector2(Mathf.Abs(pos.y - lane) > .85f ? 8.85f : 11f, lane);
                else if (pos.x < 16.66f && Mathf.Abs(pos.y - lane) > .78f)
                    target = new Vector2(16.15f, lane);
                else if (Session.GrazingOnHill && pos.x > RanchMap.EastBank + .55f)
                    target = new Vector2(25.8f + (sheep.Id % 3) * .55f, RanchMap.HillLookout.y + LaneOffset(sheep.Id));
                else
                    target = new Vector2(25.2f + (sheep.Id % 3) * .65f, lane + (pos.x > 22.4f ? LaneOffset(sheep.Id) * 3.5f : 0f));
            }
            else if (returning)
            {
                if (pos.x > 21.45f && Mathf.Abs(pos.y - lane) > .78f)
                    target = new Vector2(21.7f, lane);
                else if (pos.x > 10.1f && pos.x < 16.8f && Mathf.Abs(pos.y - lane) > .85f)
                    target = new Vector2(10.2f, lane);
                else
                    target = new Vector2(7.5f - (sheep.Id % 3) * .73f, lane);
            }
            else
                return Vector2.zero;

            return (target - pos).normalized;
        }
    }
}
