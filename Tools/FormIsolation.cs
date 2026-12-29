using System;
using Duel.Core;

// Run in a fresh PowerShell process, never register the fixture in the Unity roster.
public static class FormIsolation
{
    static void Check(bool ok, string message)
    {
        if (!ok) throw new InvalidOperationException("Form isolation: " + message);
    }

    public static string Run()
    {
        // Borrow Vergilius's rig AND weapon. Neither should grant his blood form.
        const Role id = (Role)9907;
        var stats = new FighterStats(3000, 81, 87, 4);
        var next = new FighterKit(id, "Second", 1, "", "", Skill.Scorch, Skill.Burn, Skill.Flow,
            Array.Empty<Technique>(), stats:stats, weapon:Weapon.Gladius);
        var shift = new Technique((Route)99071, "Shift", Key.J, new[]{Skill.Gouge}, direction:-1,
            cost:0, super:true, intro:12, portrait:"edge", shift:true);
        Roster.Register(new FighterKit(id, "First", 1, "", "", Skill.Scorch, Skill.Burn, Skill.Flow,
            new[]{shift}, nextForm:next));
        var m = Match.New(id, id);
        m.P1.X = 1650; m.P2.X = 1870;
        m.P1.Power = 100;
        Fight.Step(ref m, Key.Left | Key.J, 0);
        Check(m.P1.Transforming && !m.P1.BloodRitual && m.Intro == shift.Intro, "generic cut-in");
        for (int t=0; t<shift.Intro; t++) Fight.Step(ref m, 0, 0);
        Check(m.P1.Transformed && m.P1.Kit == next && !m.P1.BloodRitual &&
              m.P1.EnergyUnits == 0 && m.P1.Free, "generic shift gives no energy");
        Check(m.P1.Speed == 4 && m.P1.AttackLevel == 81 && m.P1.DefenseLevel == 87, "stats from card");

        // Mirror the new form to exercise both sides of the energy calculation.
        m.P2.Transformed = true;
        foreach (bool blind in new[]{false,true})
        {
            var duel = m;
            if (blind) duel.P1.Blind = 2;
            else duel.P1.Bleed = 2;
            duel.P1.BleedTime = 300;
            Feedback hit = default;
            for (int t=0; t<30 && hit.Kind==Contact.None; t++)
                hit = Fight.Step(ref duel, t==0 ? Key.J : Key.None, 0);
            Check(hit.Kind==Contact.Hit && hit.Source==1 && duel.P2.Burn==1, "ordinary Gladius hit");
            Check(duel.P1.Hp==stats.MaxHp-(blind?6:4), "bleed or blind damage");
            Check(duel.P1.EnergyUnits==Fight.PowerPerHit*Fight.PowerScale*Fight.MaxEnergy, "normal hit gain");
            int loss = stats.MaxHp-duel.P2.Hp-hit.HeatDamage;
            Check(loss>0 && duel.P2.EnergyUnits==loss*50*Fight.PowerScale*Fight.MaxEnergy/stats.MaxHp,
                "normal hurt gain");
        }
        return "Independent second form: cut-in, stats, energy on change/hit/hurt, Gladius, bleed, blind";
    }
}
