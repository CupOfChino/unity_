using UnityEngine;

namespace Duel.View
{
    public static partial class RienArt
    {
        // 望 · Stage.bytes uses separate pose/weapon layers, not the mod's baked film.
        // The top active part selects an anchor, independent of texture packing order.
        // Left-facing, relative to the feet in 184-unit body space. Z is the weapon
        // axis in degrees. Hide the rings when the weapon has not yet materialized.
        internal static Vector3 MangAnchor(string key)
        {
            switch(key)
            {
                // 手斧
                case "p1347_7206988211307515303_0":
                case "p1348_6045840902117287957_0": return new Vector3(-73,84,192);
                case "p1347_-7178004994322019197_0":
                case "p1348_5900468878797283760_0": return new Vector3(-59,81,185);
                case "p1347_-4822028207198846337_0":
                case "p1348_492517944205240864_0": return new Vector3(-55,89,202);
                case "p1347_-5281821536491615961_0":
                case "p1348_-5025360101693758792_0": return new Vector3(92,75,-20);
                case "p1347_-7445113978525133746_0":
                case "p1348_-2653974676480674848_0": return new Vector3(-48,162,150);
                case "p1347_6652561844202370508_0": return new Vector3(-70,82,199);
                case "p1347_-3677780020001310447_0":
                case "p1348_2288680640797682994_0": return new Vector3(-67,77,198);
                case "p1347_4323617172232043892_0":
                case "p1348_3019119353699425528_0": return new Vector3(31,180,122);
                // 锤子
                case "p1347_2841482306971358862_0":
                case "p1348_-7107487167588405715_0": return new Vector3(108,61,-20);
                case "p1347_3128248914643604646_0":
                case "p1348_-5298104917868879920_0": return new Vector3(19,199,118);
                // 鞭子
                case "p1347_5238351293975584015_0":
                case "p1348_-3064250332708078767_0": return new Vector3(-43,113,170);
                case "p1347_2732630269432812592_0":
                case "p1348_1886191237981035457_0": return new Vector3(52,192,15);
                case "p1347_892720981875091243_0":
                case "p1348_-7295135641135191521_0": return new Vector3(-80,44,204);
                case "p1347_-8314812785465328742_0":
                case "p1348_-2885344634626605095_0": return new Vector3(126,88,6);
                case "p1347_1878491020589608269_0":
                case "p1348_7689270478987318851_0": return new Vector3(-70,16,184);
                case "p1347_-7481656200670669666_0":
                case "p1348_-1136211229646553599_0": return new Vector3(-78,22,194);
                case "p1347_-3515887331546338035_0":
                case "p1348_3398253698668497092_0": return new Vector3(63,180,28);
                case "p1347_3186772824079829301_0":
                case "p1348_-2295960828278018324_0": return new Vector3(130,74,-6);
                // 锥
                case "p1347_6592526818947387344_0":
                case "p1348_-6790534144375953873_0": return new Vector3(-133,110,-178);
                case "p1347_-953880701174066690_0":
                case "p1348_-2274422519732151304_0": return new Vector3(103,109,16);
                case "p1347_1726483645600370666_0":
                case "p1348_-6971155527109190961_0": return new Vector3(103,109,14);
                case "p1347_-5691551246110823124_0":
                case "p1348_-4776964848896801221_0": return new Vector3(103,109,14);
                case "p1347_4528845444287871793_0":
                case "p1348_-3410612043930004889_0": return new Vector3(-133,110,180);
                case "p1348_6140336082235466786_0": return new Vector3(-133,110,180);
                // 刺剑
                case "p1347_-5568109726152423848_0":
                case "p1348_-6908515068224186733_0": return new Vector3(-89,102,180);
                case "p1347_8919229251508575572_0":
                case "p1348_-8595022540270882195_0": return new Vector3(-140,73,180);
                case "p1347_-4478743504356392673_0":
                case "p1348_152419324668283521_0": return new Vector3(-140,95,180);
                case "p1347_4555045022174748058_0":
                case "p1348_-567191326997586117_0": return new Vector3(-47,136,114);
                case "p1347_-6557427348702772871_0":
                case "p1348_1278627911088693328_0": return new Vector3(-68,182,114);
                case "p1347_-1682544006979971223_0":
                case "p1348_-7796107133294403236_0": return new Vector3(-68,182,114);
                case "p1348_3295993465751581360_0": return new Vector3(-68,182,114);
                // 长枪
                case "p1347_164351422104528803_0":
                case "p1348_-8589622914615122192_0": return new Vector3(-148,95,180);
                case "p1347_-6480824210903175606_0":
                case "p1348_-7036738604790649029_0": return new Vector3(-80,103,180);
                // 手半剑
                case "p1347_4899476189684902274_0":
                case "p1348_-5981336805118392649_0": return new Vector3(81,140,-16);
                case "p1347_-486625614315965201_0":
                case "p1348_-6610461179939894543_0": return new Vector3(81,140,-16);
                case "p1347_4063350443616402176_0":
                case "p1348_-1225803223598661641_0": return new Vector3(81,140,-16);
                case "p1347_1047291975344511015_0":
                case "p1348_-5516213922201486529_0": return new Vector3(-54,13,202);
                // 手半剑 · 起势
                case "p1347_821994408137040645_0":
                case "p1348_6777145235654149057_0": return new Vector3(-58,33,226);
                case "p1347_-5782294518878933457_0":
                case "p1348_-59984627048313464_0": return new Vector3(-73,33,211);
                case "p1347_-4335296548008735317_0":
                case "p1348_6115861276262933265_0": return new Vector3(-67,35,206);
                case "p1347_7737206293093300484_0":
                case "p1348_-3928939535118218403_0": return new Vector3(88,145,-10);
                case "p1347_-8384916317959445127_0": return new Vector3(88,145,-10);
                case "p1347_-3427724677750226886_0":
                case "p1348_8125086764862756616_0": return new Vector3(88,145,-10);
                case "p1347_-8476242584128716157_0":
                case "p1348_-2638505662692621606_0": return new Vector3(-89,42,198);
                // 大剑
                case "p1347_-8850285157310613424_0":
                case "p1348_1825828652584689260_0": return new Vector3(124,142,-9);
                case "p1348_128119012205280048_0": return new Vector3(124,142,-9);
                case "p1347_3306303967060271711_0":
                case "p1348_3513440796962768826_0": return new Vector3(-116,58,202);
                case "p1347_7426791129796574415_0":
                case "p1348_8723450508358138447_0": return new Vector3(94,65,-49);
                case "p1347_3339213663373005873_0":
                case "p1348_-1841199395348359908_0": return new Vector3(116,59,-22);
                // 镰刀
                case "p1347_2956747493498499534_0":
                case "p1348_-6968653541868014565_0": return new Vector3(135,194,20);
                case "p1347_3293699574508037930_0":
                case "p1348_3154673728921347473_0": return new Vector3(143,51,-24);
                case "p1347_6990340159126248593_0":
                case "p1348_9140975014220789982_0": return new Vector3(143,51,-24);
                case "p1347_8078269188669422718_0":
                case "p1348_-890264521374970115_0": return new Vector3(-133,42,206);
                case "p1347_-2570684770610879464_0":
                case "p1348_-2534682175701732119_0": return new Vector3(80,222,30);
                case "p1347_536352411546868717_0":
                case "p1348_6611803792293274818_0": return new Vector3(141,58,-14);
                case "p1347_8283873703512508318_0":
                case "p1348_7218352395265653178_0": return new Vector3(24,175,0);
                case "p1347_2544650651495157680_0":
                case "p1348_5875237937830423207_0": return new Vector3(-108,42,-164);
                default: return default;
            }
        }
    }
}
