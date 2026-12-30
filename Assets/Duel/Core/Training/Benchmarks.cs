using System;
using System.Collections.Generic;

namespace Duel.Core
{
    public static partial class Strategies
    {
        // The game and judge include the defenders. Only the three trainers
        // are exported in entrant kits and used for the training menu.
        public static readonly IReadOnlyList<Strategy> Advanced=Array.AsReadOnly(new[] {
            new Strategy("猫猫",Role.Val,()=>new Training.CatTrainerVal(),"Cat"),
            new Strategy("大肥鱼",Role.Verg,()=>new Training.FishTrainerVerg(),"Fish"),
            new Strategy("猫猫",Role.Rien,()=>new Training.CatTrainerRien(),"Cat")
        });
        public static readonly IReadOnlyList<Strategy> Bosses=LoadBosses();
        static partial void AddBosses(List<Strategy> bosses);
        static IReadOnlyList<Strategy> LoadBosses()
        {
            var list=new List<Strategy>();
            AddBosses(list);
            return list.AsReadOnly();
        }
    }
}
