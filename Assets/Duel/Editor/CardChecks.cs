using System;
using System.IO;
using Duel.Core;
using Duel.View;

public static class CardChecks
{
    static void Check(bool ok,string message)
    {
        if(!ok) throw new InvalidOperationException("Card check failed: "+message);
    }

    static void Reject(FighterPack pack,string reason)
    {
        try { pack.Compile(); }
        catch(ArgumentException) { return; }
        throw new InvalidOperationException("Expected rejection: "+reason);
    }

    // Compile without registering test fighters in the editor's live roster.
    public static string Run()
    {
        const string legacy=@"{""id"":910,""name"":""Legacy"",""rig"":""B"",""invulnerableFrames"":10,
            ""light"":""Scorch"",""heavy"":""Burn"",""special"":""Flow""}";
        var old=FighterPack.Parse(legacy).Compile();
        Check(old.Stats==FighterStats.Vergilius && old.Stats.AttackPower==100 && old.GetMove(Skill.Burn)==MoveBook.Get(Skill.Burn),"legacy rig B");
        var explicitPower=FighterPack.Parse(legacy);
        explicitPower.stats=new FighterPack.Card { maxHp=3000,attackPower=75,attackLevel=93,defenseLevel=89 };
        Check(explicitPower.Compile().Stats.AttackPower==75,"preserve explicit legacy attack power");

        var minimal=FighterPack.Parse(File.ReadAllText("Tools/FighterStarter.json")).Compile();
        Check(minimal.Stats==FighterStats.Valencina && minimal.Stats.AttackPower==100 &&
            minimal.Weapon==Weapon.None && minimal.Routes.Count==0,"minimal starter");
        var guard=FighterPack.Parse(File.ReadAllText("Tools/FighterExampleB.json")).Compile();
        Check(guard.Rig==1 && guard.BloodShield && guard.BloodTears && guard.Weapon==Weapon.Gladius &&
            guard.GetMove(Skill.Flow).Heavy==Skill.Gouge && guard.GetMove(Skill.Flow).Special==Skill.None &&
            guard.Ultimate.Portrait=="dawn" && guard.Ultimate.Beats.Count==3,"B loadout");
        var pack=FighterPack.Parse(File.ReadAllText("Tools/FighterExample.json"));
        var kit=pack.Compile();
        var stats=kit.Stats;
        Check(stats.MaxHp==3200 && stats.AttackPower==100 && stats.AttackLevel==85 && stats.DefenseLevel==82 && stats.Speed==1,"example stats");
        var point=kit.GetMove(kit.Light);
        var cut=kit.GetMove(kit.Heavy);
        Check(point.Multiplier==8000 && point.Light==Skill.Sever &&
            cut.Multiplier==11000 && cut.Heavy==Skill.Pierce,"local moves");
        Check(Roster.Get(Role.Val).GetMove(Skill.Point).Light==Skill.Rise,"template remains unchanged");
        Check(Fight.Damage(stats,FighterStats.Valencina,point)==81,"100 x 0.8 x 1.02");
        pack.stats.attackPower=125;
        Check(Fight.Damage(pack.Compile().Stats,FighterStats.Valencina,point)==102,"independent attack power");
        pack.stats.attackPower=0;
        Reject(pack,"zero attack power");
        pack.stats.attackPower=100;
        pack.skills[0].light="None";
        Check(pack.Compile().GetMove(Skill.Point).Light==Skill.None && point.Light==Skill.Sever,"remove one link");
        pack.skills[0].light="Point";
        Reject(pack,"cycle");
        pack.skills[0].light="Scorch";
        Reject(pack,"incompatible action");
        pack.skills[0].light="Sever";
        pack.skills[0].multiplier=0;
        Reject(pack,"zero multiplier");
        pack.skills[0].multiplier=.8;
        pack.stats.maxHp=0;
        Reject(pack,"zero hp");
        return "legacy defaults, stats, multipliers, links, isolation, invalid cards";
    }
}
