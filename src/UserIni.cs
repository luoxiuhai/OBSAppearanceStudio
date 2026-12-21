using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace ObsAppearanceStudio
{
    /// <summary>
    /// user.ini 读写：只改动 [Appearance] 的 Theme，其余行按原字节保留
    /// （UTF-8 BOM 与 LF/CRLF 均原样保留）。
    /// </summary>
    internal sealed class UserIni
    {
        private readonly string _path;
        private readonly bool _bom;
        private readonly List<string> _lines;
        public string Sha256 = "";
        public bool Exists;

        private UserIni(string path, bool bom, List<string> lines)
        {
            _path = path;
            _bom = bom;
            _lines = lines;
        }

        public string Path_ { get { return _path; } }

        public static UserIni Load(string path)
        {
            if (!File.Exists(path))
            {
                return new UserIni(path, false, new List<string>());
            }
            byte[] raw = File.ReadAllBytes(path);
            bool bom = raw.Length >= 3 && raw[0] == 0xEF && raw[1] == 0xBB && raw[2] == 0xBF;
            int off = bom ? 3 : 0;
            string text = Encoding.UTF8.GetString(raw, off, raw.Length - off);
            List<string> lines = new List<string>(text.Split('\n'));
            UserIni u = new UserIni(path, bom, lines);
            u.Exists = true;
            u.Sha256 = Util.Sha256File(path);
            return u;
        }

        public byte[] ToBytes()
        {
            string text = string.Join("\n", _lines.ToArray());
            byte[] body = Encoding.UTF8.GetBytes(text);
            if (!_bom) return body;
            byte[] all = new byte[body.Length + 3];
            all[0] = 0xEF; all[1] = 0xBB; all[2] = 0xBF;
            Buffer.BlockCopy(body, 0, all, 3, body.Length);
            return all;
        }

        public bool IsEmpty { get { return _lines.Count == 0; } }

        private static string KeyOf(string line)
        {
            int eq = line.IndexOf('=');
            if (eq < 0) return null;
            string k = line.Substring(0, eq).Trim();
            if (k.Length == 0 || k[0] == '[') return null;
            return k;
        }

        private static string ValueOf(string line)
        {
            int eq = line.IndexOf('=');
            if (eq < 0) return "";
            return line.Substring(eq + 1).Trim();
        }

        public string GetValue(string section, string key)
        {
            string cur = null;
            for (int i = 0; i < _lines.Count; i++)
            {
                string line = _lines[i];
                string t = line.Trim();
                if (t.Length == 0 || t[0] == ';' || t[0] == '#') continue;
                if (t[0] == '[')
                {
                    int e = t.IndexOf(']');
                    cur = e > 1 ? t.Substring(1, e - 1) : t.Substring(1);
                    continue;
                }
                if (!string.Equals(cur, section, StringComparison.OrdinalIgnoreCase)) continue;
                string k = KeyOf(line);
                if (k != null && string.Equals(k, key, StringComparison.OrdinalIgnoreCase)) return ValueOf(line);
            }
            return null;
        }

        public bool SetValue(string section, string key, string value)
        {
            string cur = null;
            int sectionStart = -1, sectionEnd = _lines.Count;
            for (int i = 0; i < _lines.Count; i++)
            {
                string line = _lines[i];
                string t = line.Trim();
                if (t.Length == 0 || t[0] == ';' || t[0] == '#') continue;
                if (t[0] == '[')
                {
                    if (string.Equals(cur, section, StringComparison.OrdinalIgnoreCase) && sectionStart >= 0 && sectionEnd == _lines.Count)
                        sectionEnd = i;
                    int e = t.IndexOf(']');
                    string name = e > 1 ? t.Substring(1, e - 1) : t.Substring(1);
                    cur = name;
                    if (string.Equals(name, section, StringComparison.OrdinalIgnoreCase) && sectionStart < 0)
                        sectionStart = i;
                    continue;
                }
                if (!string.Equals(cur, section, StringComparison.OrdinalIgnoreCase)) continue;
                string k = KeyOf(line);
                if (k != null && string.Equals(k, key, StringComparison.OrdinalIgnoreCase))
                {
                    _lines[i] = key + "=" + value;
                    return true;
                }
            }

            if (sectionStart < 0)
            {
                if (_lines.Count > 0 && _lines[_lines.Count - 1].Trim().Length != 0) _lines.Add("");
                _lines.Add("[" + section + "]");
                _lines.Add(key + "=" + value);
                return true;
            }

            // 插到该节最后一个非空行之后
            int insertAt = sectionStart + 1;
            for (int i = sectionStart + 1; i < sectionEnd; i++)
            {
                string t = _lines[i].Trim();
                if (t.Length > 0 && t[0] != ';' && t[0] != '#') insertAt = i + 1;
            }
            _lines.Insert(insertAt, key + "=" + value);
            return true;
        }

        public string Theme
        {
            get { return GetValue("Appearance", "Theme"); }
        }

        public void SetTheme(string id)
        {
            SetValue("Appearance", "Theme", id);
        }

        public void Save()
        {
            Util.AtomicWrite(_path, ToBytes());
            Sha256 = Util.Sha256File(_path);
        }
    }
}
