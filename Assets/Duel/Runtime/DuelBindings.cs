using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Duel.Core;
using UnityEngine;

namespace Duel.View
{
    // Combat actions through Finale follow the bits in Duel.Core.Key.
    public enum DuelAction
    {
        Left, Right, Light, Heavy, Skill, Guard, Dodge, Special, Jump, Down, Finale,
        Dummy, Swap, Restart, Debug, Training, Replay, Player, Opponent, Charge, Arena
    }

    public sealed class DuelBindings
    {
        const string Pref = "ProjectDuel.Keyboard.v4", V3Pref = "ProjectDuel.Keyboard.v3",
            PreviousPref = "ProjectDuel.Keyboard.v2",
            LegacyPref = "ProjectDuel.Keyboard.v1";
        static readonly KeyCode[] Defaults = {
            KeyCode.A, KeyCode.D, KeyCode.J, KeyCode.K, KeyCode.L, KeyCode.U, KeyCode.I, KeyCode.W, KeyCode.Space,
            KeyCode.S, KeyCode.F, KeyCode.T, KeyCode.Tab, KeyCode.R, KeyCode.F1, KeyCode.F2, KeyCode.F3, KeyCode.F4,
            KeyCode.F5, KeyCode.F6, KeyCode.F7
        };
        public static int Count => Defaults.Length;
        readonly KeyCode[] codes;
        readonly string[] names = new string[Count];
        readonly Dictionary<string,string> hints = new Dictionary<string,string>();
        static readonly Regex Tokens = new Regex(@"(?<![A-Za-z0-9_])[ADJKLUIWF](?![A-Za-z0-9_])");

        public DuelBindings() : this((KeyCode[])Defaults.Clone()) {}
        DuelBindings(KeyCode[] keys)
        {
            codes=keys;
            for(int i=0;i<Count;i++) names[i]=Display(keys[i]);
        }

        public KeyCode this[DuelAction action] => codes[(int)action];
        public string Name(DuelAction action) => names[(int)action];
        public int Owner(KeyCode key) => Array.IndexOf(codes,key);

        // Return a new layout so the live game never sees a half-edited or duplicate binding.
        public DuelBindings With(DuelAction action, KeyCode code)
        {
            if(!Allowed(code)) throw new ArgumentException("Not a bindable key",nameof(code));
            int owner=Owner(code), index=(int)action;
            var copy=(KeyCode[])codes.Clone();
            if(owner>=0) copy[owner]=codes[index];
            copy[index]=code;
            return new DuelBindings(copy);
        }

        public string Serialize()
        {
            return string.Join(",",Array.ConvertAll(codes,k=>((int)k).ToString()));
        }
        public static DuelBindings Parse(string data)
        {
            if(string.IsNullOrEmpty(data) || data.Length>Count*5) return new DuelBindings();
            var parts=data.Split(',');
            bool v1=parts.Length==16, old=v1 || parts.Length==17;
            bool addFinale=old || parts.Length==20;
            if(!addFinale && parts.Length!=Count) return new DuelBindings();
            var result=new KeyCode[Count];
            for(int i=0;i<parts.Length;i++)
            {
                if(!int.TryParse(parts[i],out int n)) return new DuelBindings();
                var code=(KeyCode)n;
                if(!Allowed(code) || Array.IndexOf(result,code)>=0) return new DuelBindings();
                int index=v1 && i>=(int)DuelAction.Special?i+1:i;
                if(old && index>=(int)DuelAction.Jump) index+=2;
                if(addFinale && index>=(int)DuelAction.Finale) index++;
                result[index]=code;
            }
            if(old)
            {
                // Only move the old default dummy binding. Custom assignments always win.
                if(result[(int)DuelAction.Dummy]==KeyCode.Space)
                    result[(int)DuelAction.Dummy]=KeyCode.None;
                void Assign(DuelAction action, params KeyCode[] alternatives)
                {
                    int slot=(int)action;
                    if(result[slot]!=KeyCode.None) return;
                    bool Available(KeyCode k) => Array.IndexOf(result,k)<0;
                    result[slot]=Available(Defaults[slot])?Defaults[slot]:Array.Find(alternatives,Available);
                    if(result[slot]==KeyCode.None) result[slot]=Array.Find(Defaults,Available);
                }
                Assign(DuelAction.Special,KeyCode.E,KeyCode.Q,KeyCode.LeftShift);
                Assign(DuelAction.Jump,KeyCode.LeftShift,KeyCode.UpArrow);
                Assign(DuelAction.Down,KeyCode.DownArrow);
                Assign(DuelAction.Dummy,KeyCode.G,KeyCode.H);
                Assign(DuelAction.Arena,KeyCode.F8,KeyCode.F9);
            }
            // Preserve existing remaps even when the player already uses F.
            if(addFinale)
            {
                var key=KeyCode.F;
                if(Array.IndexOf(result,key)>=0)
                    key=Array.Find(new[]{KeyCode.G,KeyCode.H,KeyCode.Q,KeyCode.E,KeyCode.V,KeyCode.B},k=>Array.IndexOf(result,k)<0);
                result[(int)DuelAction.Finale]=key!=KeyCode.None ? key : Array.Find(Defaults,k=>Array.IndexOf(result,k)<0);
            }
            return new DuelBindings(result);
        }

        public static DuelBindings Load() => Parse(PlayerPrefs.GetString(Pref,
            PlayerPrefs.GetString(V3Pref,PlayerPrefs.GetString(PreviousPref,PlayerPrefs.GetString(LegacyPref,"")))));
        public void Save()
        {
            PlayerPrefs.SetString(Pref,Serialize());
            PlayerPrefs.Save();
        }

        public Key Combat(Func<KeyCode,bool> pressed)
        {
            Key result=Key.None;
            for(int i=0;i<(int)DuelAction.Dummy;i++)
                if(pressed(codes[i])) result|=(Key)(1<<i);
            return result;
        }

        public string Buttons(Key key)
        {
            if(key==Key.None) return "—";
            string result="";
            for(int i=0;i<(int)DuelAction.Dummy;i++)
                if(((int)key & (1<<i))!=0)
                    result=result.Length==0?names[i]:result+" + "+names[i];
            return result;
        }

        // Translate tokens once, even when e.g. J and K trade places. Never edit pack data.
        public string Hint(string source)
        {
            if(string.IsNullOrEmpty(source)) return "";
            if(!hints.TryGetValue(source,out string s))
            {
                s=Tokens.Replace(source,m=>m.Value=="F" ? Name(DuelAction.Finale) : names["ADJKLUIW".IndexOf(m.Value[0])]);
                hints.Add(source,s);
            }
            return s;
        }

        public static bool Allowed(KeyCode k)
        {
            if(k>=KeyCode.A && k<=KeyCode.Z || k>=KeyCode.Alpha0 && k<=KeyCode.Alpha9 ||
                k>=KeyCode.Keypad0 && k<=KeyCode.F15) return true;
            switch(k)
            {
                case KeyCode.Tab: case KeyCode.Space: case KeyCode.Backspace: case KeyCode.Return:
                case KeyCode.Delete: case KeyCode.Pause: case KeyCode.CapsLock: case KeyCode.ScrollLock:
                case KeyCode.Numlock: case KeyCode.LeftAlt: case KeyCode.RightAlt:
                case KeyCode.LeftControl: case KeyCode.RightControl:
                case KeyCode.LeftShift: case KeyCode.RightShift:
                case KeyCode.BackQuote: case KeyCode.Minus: case KeyCode.Equals:
                case KeyCode.LeftBracket: case KeyCode.RightBracket: case KeyCode.Backslash:
                case KeyCode.Semicolon: case KeyCode.Quote: case KeyCode.Comma:
                case KeyCode.Period: case KeyCode.Slash: return true;
                default: return false;
            }
        }

        public static string Display(KeyCode k)
        {
            if(k>=KeyCode.Alpha0 && k<=KeyCode.Alpha9) return (k-KeyCode.Alpha0).ToString();
            if(k>=KeyCode.Keypad0 && k<=KeyCode.Keypad9) return "Num"+(k-KeyCode.Keypad0);
            switch(k)
            {
                case KeyCode.LeftArrow:return "←";
                case KeyCode.RightArrow:return "→";
                case KeyCode.UpArrow:return "↑";
                case KeyCode.DownArrow:return "↓";
                case KeyCode.LeftControl:return "左Ctrl";
                case KeyCode.RightControl:return "右Ctrl";
                case KeyCode.LeftShift:return "左Shift";
                case KeyCode.RightShift:return "右Shift";
                case KeyCode.LeftAlt:return "左Alt";
                case KeyCode.RightAlt:return "右Alt";
                case KeyCode.Space:return "空格";
                case KeyCode.Return:return "Enter";
                case KeyCode.Backspace:return "退格";
                case KeyCode.Insert:return "Ins";
                case KeyCode.Delete:return "Del";
                case KeyCode.PageUp:return "PgUp";
                case KeyCode.PageDown:return "PgDn";
                case KeyCode.CapsLock:return "Caps";
                case KeyCode.ScrollLock:return "ScrLk";
                case KeyCode.Numlock:return "Num锁";
                case KeyCode.KeypadEnter:return "小回车";
                case KeyCode.KeypadPlus:return "Num+";
                case KeyCode.KeypadMinus:return "Num-";
                case KeyCode.KeypadMultiply:return "Num×";
                case KeyCode.KeypadDivide:return "Num/";
                case KeyCode.KeypadPeriod:return "Num.";
                case KeyCode.KeypadEquals:return "Num=";
                case KeyCode.Minus:return "-";
                case KeyCode.Equals:return "=";
                case KeyCode.LeftBracket:return "[";
                case KeyCode.RightBracket:return "]";
                case KeyCode.BackQuote:return "`";
                case KeyCode.Backslash:return "\\";
                case KeyCode.Semicolon:return ";";
                case KeyCode.Quote:return "'";
                case KeyCode.Comma:return ",";
                case KeyCode.Period:return ".";
                case KeyCode.Slash:return "/";
                default:return k.ToString();
            }
        }
    }
}
