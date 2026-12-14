using System.Collections.Generic;
using UnityEngine;
using static BorderCollieRanch.RanchStage;
using static BorderCollieRanch.RanchLandscape;

namespace BorderCollieRanch
{
    public sealed class RanchWorldView
    {
        readonly Camera camera;
        readonly RanchStage stage = new("牧场地景");
        readonly RanchPortraits portraits;
        readonly RanchActor player, merchant;
        RanchActor dog;
        DogBreed breed;
        readonly Dictionary<int, RanchActor> sheep = new();
        readonly List<int> sold = new();
        readonly MeshFilter[] plants = new MeshFilter[RanchMap.CropPlantCount];
        readonly Mesh[,] crops = new Mesh[2, 2];
        readonly Transform[] grass = new Transform[RanchMap.GrassPatchCount];
        readonly Transform[] wear = new Transform[RanchMap.GrassPatchCount];
        readonly Dictionary<Vector2Int, (Transform soil, MeshFilter plant)> land = new();
        readonly List<Vector2Int> removed = new();
        readonly RanchHillGate hillGate;
        readonly RanchTrike trike;
        readonly Mesh melon;
        readonly Transform gate, marker, mineHint, mineEntrance, preview;
        readonly Mesh soilTile, tree, valid, invalid;
        readonly Transform[] weatherMotes = new Transform[42], workMotes = new Transform[9];
        readonly Transform tool, bag;
        readonly Mesh wool, grain;
        Transform fences;
        Vector2 cameraCenter, cameraSpeed;
        bool expanded;
        float evening, night;

        public Sprite MerchantPortrait => portraits.MerchantPortrait;
        public Sprite DogPortrait(DogBreed dogBreed) => portraits.DogPortrait(dogBreed);
        public Sprite CropPortrait(CropKind crop) => portraits.CropPortrait(crop);

        public RanchWorldView(Camera camera, Texture2D sprites)
        {
            this.camera = camera;
            portraits = new RanchPortraits(sprites);
            camera.orthographicSize = RanchMap.ViewHeightPixels / (2f * RanchMap.Ppu);
            Build(stage);
            player = RanchActor.Farmer(stage);
            merchant = RanchActor.Farmer(stage, true);
            gate = stage.Place(stage.Shape("大门", GatePanel), at: At(RanchMap.Gate));
            BuildFence(false);
            trike = new RanchTrike(stage, false);
            hillGate = new RanchHillGate(stage);
            melon = stage.Shape("西瓜", RanchTownModels.Melon);
            mineEntrance = stage.Place(stage.Shape("金矿入口", Entrance));
            mineHint = stage.Place(stage.Shape("矿点", m => Ring(m, 0xffbc29)), shadows: false);
            marker = stage.Place(stage.Shape("牧犬指令", m => Ring(m, 0xffec93)), shadows: false);
            valid = Outline("可开垦", 0xc3ff70);
            invalid = Outline("不可用", 0xff6451);
            preview = stage.Place(valid, shadows: false);
            soilTile = stage.Shape("开垦地块", m =>
            {
                m.Box(0x7c5030, 0, .044f, 0, .991f, .088f, .991f);
                for (int j = -1; j <= 1; j++) m.Box(0xae7144, 0, .096f, j * .305f, .94f, .074f, .238f);
            });
            tree = stage.Shape("榆树", Tree);
            for (int i = 0; i < 2; i++)
                for (int j = 0; j < 2; j++)
                    crops[i, j] = stage.Shape((i == 0 ? "小麦" : "玉米") + (j == 0 ? "苗" : "穗"), m => Crop(m, i == 1, j == 1));
            for (int i = 0; i < plants.Length; i++)
                plants[i] = stage.Place(crops[0, 0], at: At(RanchMap.CropPlantPosition(i), .14f)).GetComponent<MeshFilter>();
            Mesh tuft = stage.Shape("牧草", m =>
            {
                for (int j = -2; j <= 2; j++)
                    m.Beam(j % 2 == 0 ? 0x609335 : 0x80ac36, new(j * .058f, 0, 0),
                        new(j * .137f, .48f - .092f * Mathf.Abs(j), j % 2 * .145f), .147f, 0, 4);
            });
            Mesh stubble = stage.Shape("吃过的草地", m => m.Oval(0xb59b51, 0, 0, 0, .93f, .039f, .57f));
            for (int i = 0; i < grass.Length; i++)
            {
                var p = At(RanchMap.GrassPatchPosition(i), .017f);
                grass[i] = stage.Place(tuft, at: p, shadows: false);
                grass[i].localRotation = Quaternion.Euler(0, i * 63, 0);
                wear[i] = stage.Place(stubble, at: p, shadows: false);
            }
            rainMesh = stage.Shape("雨丝", m => m.Box(0xa6dcff, 0, 0, 0, .029f, .57f, .031f, roll: -19));
            windMesh = stage.Shape("落叶", m => m.Oval(0xf9d465, 0, 0, 0, .22f, .068f, .112f, 5, 3));
            for (int i = 0; i < weatherMotes.Length; i++)
                weatherMotes[i] = stage.Place(rainMesh, shadows: false);
            wool = stage.Shape("羊毛", m => m.Oval(0xffefcf, 0, 0, 0, .28f, .28f, .28f));
            grain = stage.Shape("谷粒", m => m.Oval(0xffbe43, 0, 0, 0, .11f, .181f, .129f));
            for (int i = 0; i < workMotes.Length; i++) workMotes[i] = stage.Place(grain);
            tool = stage.Place(stage.Shape("农具", m =>
            {
                m.Box(0x834f32, 0, 0, 0, .086f, .61f, .08f);
                m.Box(0xcde1dc, .123f, .31f, 0, .33f, .11f, .071f);
            }));
            bag = stage.Place(stage.Shape("谷袋", m => m.Oval(0xcd8a43, 0, 0, 0, .38f, .48f, .37f)));
            ResetCamera(RanchMap.PlayerStart);
        }

        readonly Mesh rainMesh, windMesh;

        void BuildFence(bool wide)
        {
            if (fences) Object.Destroy(fences.gameObject);
            fences = stage.Place(stage.Shape(wide ? "扩建围栏" : "围栏", m => Fence(m, wide)));
        }

        static void Ring(RanchModel m, int color)
        {
            for (int j = 0; j < 16; j++)
            {
                float a = j * Mathf.PI / 8;
                m.Box(color, .53f * Mathf.Sin(a), 0, .53f * Mathf.Cos(a), .177f, .045f, .067f, yaw: j * 22.5f);
            }
        }

        Mesh Outline(string name, int color) => stage.Shape(name, m =>
        {
            for (int s = -1; s <= 1; s += 2)
            {
                m.Box(color, s * .474f, 0, 0, .052f, .042f, 1);
                m.Box(color, 0, 0, s * .474f, 1, .042f, .052f);
            }
        });

        internal void ShowLandPreview(Vector2Int? cell, bool allowed)
        {
            preview.gameObject.SetActive(cell.HasValue);
            if (!cell.HasValue) return;
            preview.localPosition = At(RanchMap.LandCenter(cell.Value), .165f);
            preview.GetComponent<MeshFilter>().sharedMesh = allowed ? valid : invalid;
        }

        internal void ShowMine(RanchMineProgress mine, bool hint)
        {
            Vector2 center = RanchMap.LandCenter(mine.Cell);
            mineEntrance.gameObject.SetActive(mine.Discovered);
            mineEntrance.localPosition = At(center);
            mineHint.gameObject.SetActive(hint && !mine.Discovered);
            mineHint.localPosition = At(center, .095f);
            mineHint.localScale = Vector3.one * (1.38f + .18f * Mathf.Sin(Time.time * 5));
        }

        internal void SetVisible(bool visible) => stage.Root.gameObject.SetActive(visible);

        public void Dispose()
        {
            portraits.Dispose();
            stage.Dispose();
        }

        public void ResetCamera(Vector2 target)
        {
            cameraCenter = CameraTarget(target);
            cameraSpeed = Vector2.zero;
            SetCamera();
        }

        static Vector2 CameraTarget(Vector2 target) =>
            new(Mathf.Clamp(target.x + 1.2f, 13f, RanchMap.Width - 13f), Mathf.Clamp(target.y + .9f, 8.5f, 15.5f));

        void SetCamera()
        {
            float aspect = (float)RanchMap.ViewWidthPixels / RanchMap.ViewHeightPixels;
            float ratio = (float)Screen.width / Mathf.Max(1, Screen.height) / aspect;
            camera.rect = ratio > 1 ? new Rect((1 - 1 / ratio) / 2, 0, 1 / ratio, 1) : new Rect(0, (1 - ratio) / 2, 1, ratio);
            camera.aspect = aspect;
            RanchStage.Aim(camera, cameraCenter);
        }

        public void Render(HerdSimulation sim, float time, float deltaTime, RanchWork work, float workProgress, Sheep workSheep, float story)
        {
            RanchSession run = sim.Session;
            if (story >= 0f)
            {
                Vector2 focus = story < .52f
                    ? Vector2.Lerp(RanchMap.Market, new Vector2(18f, RanchMap.Lane), Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.29f, .52f, story)))
                    : Vector2.Lerp(new Vector2(18f, RanchMap.Lane), RanchMap.HillLookout, Mathf.SmoothStep(0f, 1f, (story - .52f) / .48f));
                cameraCenter = CameraTarget(focus);
            }
            else
                cameraCenter = Vector2.SmoothDamp(cameraCenter, CameraTarget(sim.Player), ref cameraSpeed, .27f, Mathf.Infinity, deltaTime);
            SetCamera();

            if (run.Expanded != expanded)
            {
                expanded = run.Expanded;
                BuildFence(expanded);
            }

            bool isNight = run.Phase is DayPhase.Evening or DayPhase.Completed;
            evening = Mathf.MoveTowards(evening, run.Phase == DayPhase.Returning ? 1f : 0f, deltaTime * .48f);
            night = Mathf.MoveTowards(night, isNight ? 1f : 0f, deltaTime * .58f);
            Color tint = Color.Lerp(Color.white, new Color(1f, .87f, .75f), evening);
            tint = Color.Lerp(tint, new Color(.73f, .79f, .91f), night);
            tint *= run.Weather == RanchWeather.Rain ? new Color(.86f, .94f, 1f) :
                run.Weather == RanchWeather.Wind ? new Color(.96f, .99f, .91f) : Color.white;
            stage.Material.SetVector("_Tint", tint.linear);
            stage.Material.SetVector("_Player", World(sim.Player));
            stage.Material.SetVector("_Dog", World(sim.Dog));
            gate.gameObject.SetActive(!run.GateOpen && !run.ServiceGateOpen);
            trike.Draw(RanchMap.Trike, 0, run.Melons, 0);
            hillGate.Draw(run, story, time, deltaTime);
            RenderLand(run, work, workProgress);
            DrawWeather(run.Weather, time);
            DrawWork(sim.Player, work, workProgress, workSheep);

            if (story >= 0)
                player.Move(RanchMap.Market + new Vector2(-.85f, -1.17f), Vector2.zero, 1, time, .04f);
            else
                player.Move(sim.Player, sim.PlayerMotion, sim.PlayerFacing, time, Floor(sim.Player));
            if (dog == null || breed != run.ActiveDog)
            {
                if (dog != null) Object.Destroy(dog.Root.gameObject);
                breed = run.ActiveDog;
                dog = RanchActor.Dog(stage, breed);
            }
            dog.Move(sim.Dog, sim.DogMotion, sim.DogFacing, time, Floor(sim.Dog));
            merchant.Move(RanchMap.Market + new Vector2(.7f, .52f), Vector2.zero, -1, time);
            marker.gameObject.SetActive(sim.DogMode != DogMode.Follow);
            marker.localPosition = At(sim.DogTarget, Floor(sim.DogTarget) + .062f);
            marker.localScale = Vector3.one * (sim.DogMode == DogMode.Stay ? .7f : 1 + Mathf.Sin(time * 8) * .13f);

            sold.Clear();
            foreach (int id in sheep.Keys) sold.Add(id);
            foreach (Sheep animal in run.Flock)
            {
                if (!sheep.TryGetValue(animal.Id, out RanchActor actor))
                    sheep.Add(animal.Id, actor = RanchActor.MakeSheep(stage, animal));
                sold.Remove(animal.Id);
                bool shaving = work == RanchWork.Shear && animal == workSheep && workProgress > .62f;
                actor.Graze(animal, sim.Config, time, shaving, Floor(animal.Position));
            }
            foreach (int id in sold)
            {
                Object.Destroy(sheep[id].Root.gameObject);
                sheep.Remove(id);
            }
        }

        void RenderLand(RanchSession run, RanchWork work, float progress)
        {
            for (int i = 0; i < plants.Length; i++)
            {
                bool visible = run.HasCropPlant(i) && (work != RanchWork.Harvest || i >= plants.Length * Mathf.InverseLerp(.08f, .78f, progress));
                plants[i].gameObject.SetActive(visible);
                if (!visible) continue;
                plants[i].sharedMesh = crops[(int)run.CropKind, run.CropGrowth > .56f ? 1 : 0];
                plants[i].transform.localScale = Vector3.one * (run.Crop == CropStage.Ready ? 1 : Mathf.Lerp(.44f, .96f, run.CropGrowth));
            }
            for (int i = 0; i < grass.Length; i++)
            {
                bool covered = run.GrassCovered(i);
                float remaining = run.GrassRemaining(i);
                float grazed = run.GrassWear(i);
                grass[i].gameObject.SetActive(!covered);
                grass[i].localScale = Vector3.one * Mathf.Lerp(.18f, .86f + .19f * Mathf.Sin(i * 78), remaining);
                wear[i].gameObject.SetActive(!covered && grazed > .045f);
                wear[i].localScale = new Vector3(grazed, 1, grazed);
            }
            removed.Clear();
            foreach (var entry in land)
                if (!run.Land.Occupied(entry.Key)) removed.Add(entry.Key);
            foreach (var key in removed)
            {
                Object.Destroy(land[key].plant.gameObject);
                Object.Destroy(land[key].soil.gameObject);
                land.Remove(key);
            }
            foreach (var tile in run.Land.Tiles.Values)
            {
                Vector2 p = RanchMap.LandCenter(tile.Cell);
                if (!land.TryGetValue(tile.Cell, out var pair))
                {
                    pair = (stage.Place(soilTile, at: At(p)), stage.Place(tree).GetComponent<MeshFilter>());
                    land.Add(tile.Cell, pair);
                }
                bool isTree = tile.Plant == LandPlant.Tree;
                pair.soil.gameObject.SetActive(!isTree);
                pair.plant.gameObject.SetActive(tile.Plant != LandPlant.None);
                if (tile.Plant == LandPlant.None) continue;
                bool ready = tile.ReadyDay <= run.Day;
                pair.plant.sharedMesh = isTree ? tree : tile.Plant == LandPlant.Melon && ready ? melon : crops[tile.Plant == LandPlant.Corn ? 1 : 0, ready ? 1 : 0];
                pair.plant.transform.localPosition = At(p, isTree ? 0 : .13f);
                pair.plant.transform.localScale = Vector3.one * (isTree ? ready ? .84f : .36f : ready ? 1 : .63f);
            }
        }

        RanchWeather lastWeather = (RanchWeather)(-1);
        void DrawWeather(RanchWeather weather, float t)
        {
            bool rain = weather == RanchWeather.Rain;
            for (int i = 0; i < weatherMotes.Length; i++)
            {
                var mote = weatherMotes[i];
                if (weather != lastWeather)
                {
                    mote.gameObject.SetActive(rain || weather == RanchWeather.Wind && i < 20);
                    mote.GetComponent<MeshFilter>().sharedMesh = rain ? rainMesh : windMesh;
                }
                if (!mote.gameObject.activeSelf) continue;
                float x = Mathf.Repeat(i * 4.731f + t * (rain ? -3 : 6), 27) - 13.5f;
                float y = Mathf.Repeat(i * 3.721f - t * (rain ? 12 : .6f), 16) - 8;
                mote.localPosition = At(cameraCenter + new Vector2(x, y - 2.1f), 3.5f);
                mote.localRotation = rain ? Quaternion.identity : Quaternion.Euler(t * 119, i * 71, t * 97);
            }
            lastWeather = weather;
        }

        void DrawWork(Vector2 playerPosition, RanchWork work, float progress, Sheep animal)
        {
            bool scatter = work is RanchWork.Sow or RanchWork.Feed;
            bool shear = work == RanchWork.Shear;
            tool.gameObject.SetActive(!scatter && work != RanchWork.None);
            bag.gameObject.SetActive(scatter);
            Vector2 target = animal == null ? RanchMap.Field.ClosestPoint(playerPosition) : animal.Position;
            Transform held = scatter ? bag : tool;
            held.localPosition = At(playerPosition + Vector2.ClampMagnitude(target - playerPosition, .7f), .77f);
            held.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(progress * 23) * 53 - 28);
            for (int i = 0; i < workMotes.Length; i++)
            {
                var mote = workMotes[i];
                float lift = Mathf.InverseLerp(shear ? .36f : .08f, 1, progress - i * .028f);
                mote.gameObject.SetActive(work != RanchWork.None && lift > 0);
                if (!mote.gameObject.activeSelf) continue;
                mote.GetComponent<MeshFilter>().sharedMesh = shear ? wool : grain;
                Vector2 at = animal == null ? RanchMap.CropPlantPosition(i * 2) : animal.Position;
                mote.localPosition = At(Vector2.Lerp(at, playerPosition, scatter ? 1 - lift : lift) + Vector2.right * ((i % 3 - 1) * .19f),
                    .77f + Mathf.Sin(lift * Mathf.PI) * 1.1f);
            }
        }
    }
}
