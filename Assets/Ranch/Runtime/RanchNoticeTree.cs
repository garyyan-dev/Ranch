using System.Linq;

namespace BorderCollieRanch
{
    // Leaf counts update their ancestors, so the same notices drive every level of the menu.
    internal sealed class RanchNoticeTree
    {
        internal sealed class Node
        {
            readonly Node parent;
            public int Count { get; private set; }

            public Node(Node parent = null) => this.parent = parent;

            public void SetLeafCount(int count) => Add(count - Count);

            void Add(int delta)
            {
                if (delta == 0)
                    return;
                Count += delta;
                parent?.Add(delta);
            }
        }

        public readonly Node Store = new();
        public readonly Node Sell;
        public readonly Node Goods;
        public readonly Node Wool;
        public readonly Node Crops;
        public readonly Node Wheat;
        public readonly Node Corn;
        public readonly Node Sheep, Gold, Pumpkins;

        public RanchNoticeTree()
        {
            Sell = new Node(Store);
            Goods = new Node(Sell);
            Wool = new Node(Goods);
            Crops = new Node(Goods);
            Wheat = new Node(Crops);
            Corn = new Node(Crops);
            Gold = new Node(Goods);
            Pumpkins = new Node(Crops);
            Sheep = new Node(Sell);
        }

        public void Update(RanchSession run)
        {
            Wool.SetLeafCount(run.Wool);
            Wheat.SetLeafCount(run.Produce);
            Corn.SetLeafCount(run.Corn);
            Gold.SetLeafCount(run.Gold);
            Pumpkins.SetLeafCount(run.Pumpkins);
            int sellableSheep = 0;
            if (!run.CanTradeWhileGrazing)
                foreach (Sheep sheep in run.Flock)
                    if (sheep.Adult && sheep.Breed != SheepBreed.Leader)
                        sellableSheep++;
            Sheep.SetLeafCount(sellableSheep);
        }
    }

    internal readonly struct RanchPendingWork
    {
        public readonly int Shear, Harvest, Melons, Grain, Wool;
        public bool Any => Shear + Harvest + Melons + Grain + Wool > 0;

        public RanchPendingWork(RanchSession run, RanchConfig config, bool includeSales = true)
        {
            Shear = run.Flock.Count(sheep => sheep.CanShear(config));
            var ripe = run.Land.ReadyYield(run.Day);
            Harvest = (run.Crop == CropStage.Ready ? run.CropPlantsRemaining : 0) + ripe.grain;
            Melons = ripe.melons;
            Grain = includeSales ? run.Produce + run.Corn : 0;
            Wool = includeSales ? run.Wool : 0;
        }
    }
}
