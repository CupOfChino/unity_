namespace Duel.Core
{
    public static partial class Strategies
    {
        static partial void AddBosses(System.Collections.Generic.List<Strategy> bosses)
        {
            bosses.Add(new Strategy("小 Dot",Role.Val,()=>new Defenders.DotBossVal(),"Dot"));
            bosses.Add(new Strategy("小 Dot",Role.Verg,()=>new Defenders.DotBossVerg(),"Dot"));
            bosses.Add(new Strategy("小 Dot",Role.Rien,()=>new Defenders.DotBossRien(),"Dot"));
        }
    }
}
