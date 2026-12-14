namespace BorderCollieRanch
{
    internal enum MerchantLine
    {
        Welcome, Closed, GreetFlock, RestPasture, SeedAdvice, HillStory, SellWool, SellWheat, SellCorn,
        SellSheep, BuyWheatSeed, BuyCornSeed, KeepSeed, BuyLamb, ExpandPen, RecruitDog, SwitchDog, OrderDone, OrderWaiting,
        RemindShear, RemindHarvest, RemindSell, RemindShearHarvest, RemindShearSell, RemindHarvestSell, RemindAll
    }

    internal enum FarmerLine { LeadOut, Sow, FindFlock, BringHome, AskMerchant }

    internal static class RanchMerchantDialogue
    {
        public static string Text(MerchantLine line) => line switch
        {
            MerchantLine.Welcome => "哎，来啦。今天带了什么好东西？",
            MerchantLine.Closed => "别急，先把羊收回去。关了羊圈再来，我还在呢。",
            MerchantLine.GreetFlock => "替我向大白问个好。",
            MerchantLine.RestPasture => "草少了就换另一块，别逮着一块吃。",
            MerchantLine.SeedAdvice => "要买种子的话，记得给它们留够两天。",
            MerchantLine.HillStory => "桥边的草歇一歇，带羊往北走吧。",
            MerchantLine.SellWool => "这团羊毛可真蓬松。来，金币你拿好。",
            MerchantLine.SellWheat => "这麦子不错，我都收了。来，金币拿好。",
            MerchantLine.SellCorn => "这玉米长得真好。这一批，我都要了。",
            MerchantLine.SellSheep => "放心，我会给这只羊找个好去处。",
            MerchantLine.BuyWheatSeed => "小麦种给你装好了，等地空了就能播。",
            MerchantLine.BuyCornSeed => "这包是玉米种，等地腾出来再播。",
            MerchantLine.KeepSeed => "我挑了饱满的麦粒做种，收好吧。",
            MerchantLine.BuyLamb => "小家伙已经进羊圈了，记得去看看它。",
            MerchantLine.ExpandPen => "新栅栏搭好啦，羊圈又宽敞了些。",
            MerchantLine.RecruitDog => "新伙伴已经跟上你了，带它试试赶羊吧。",
            MerchantLine.SwitchDog => "它认得你，让它跟着你去牧场吧。",
            MerchantLine.OrderDone => "织布要的羊毛到齐啦，这是你的报酬。",
            MerchantLine.OrderWaiting => "织布坊还缺羊毛，凑齐了再来找我吧。",
            MerchantLine.RemindShear => "等会儿，有几只羊的毛长齐了。剪完再结算吧。",
            MerchantLine.RemindHarvest => "田里还有熟了的庄稼呢。去收了，再回来结算吧。",
            MerchantLine.RemindSell => "先等等，背包里还有货能卖。要不去集市看看？",
            MerchantLine.RemindShearHarvest => "羊毛该剪了，地里的庄稼也熟了。忙完再来吧。",
            MerchantLine.RemindShearSell => "羊毛还没剪完呢。背包里的货，也可以拿来卖。",
            MerchantLine.RemindHarvestSell => "地里还有庄稼没收，背包里也有货没卖。你再看看？",
            MerchantLine.RemindAll => "先去剪羊毛、收庄稼吧。背包里的货，也能到集市卖。",
            _ => ""
        };

        public static string Text(FarmerLine line) => line switch
        {
            FarmerLine.LeadOut => "大白，走吧，今天还是你带头！",
            FarmerLine.Sow => "慢慢撒，给每一株留点地方。",
            FarmerLine.FindFlock => "让我看看，羊都跑哪儿去了？",
            FarmerLine.BringHome => "把羊都带回去，今天就踏实了。",
            FarmerLine.AskMerchant => "回头去集市，问问林姨吧。",
            _ => ""
        };

        public static MerchantLine Reminder(RanchPendingWork pending)
        {
            bool selling = pending.Grain + pending.Wool > 0;
            return (pending.Shear > 0, pending.Harvest + pending.Melons > 0, selling) switch
            {
                (true, true, true) => MerchantLine.RemindAll,
                (true, true, false) => MerchantLine.RemindShearHarvest,
                (true, false, true) => MerchantLine.RemindShearSell,
                (false, true, true) => MerchantLine.RemindHarvestSell,
                (true, false, false) => MerchantLine.RemindShear,
                (false, true, false) => MerchantLine.RemindHarvest,
                _ => MerchantLine.RemindSell
            };
        }
    }
}
