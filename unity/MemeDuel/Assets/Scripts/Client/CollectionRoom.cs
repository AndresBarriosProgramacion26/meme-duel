using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;
using static MemeDuel.G;
using static MemeDuel.Swatch;

namespace MemeDuel
{
    // Display indices live for one catalogue load. Only stable card IDs go to disk or to Rust.
    internal sealed partial class CollectionRoom
    {
        [Serializable] sealed class Album
        {
            public string[] pins = Array.Empty<string>();
            public Deck[] slots = Array.Empty<Deck>();
        }

        enum Window { None, Inspect, Filter, Shelf, Confirm, Sample }
        enum ArtFilter { All, Pending, Expanded, Animated, Verified }
        const string FileKey = "collection";
        const string SearchField = "collection-search", NameField = "collection-name";
        const int DeckRows = 7, ShelfSize = 9, MaxName = 48;
        const float Ratio = 708f / 440f;
        static readonly Color Backdrop = C(0x070e25), Slab = C(0x101e43), Rail = C(0x2a426f),
            Warning = C(0xff91ae), Candy = C(0xff79af);
        static readonly string[] Tabs = { "Tất cả", "Quái", "Phép", "Bẫy", "Bộ phụ", "Trong bộ" };
        static readonly string[] Orders = { "Ưu tiên bộ", "Tên A–Z", "Theo mã", "Công cao", "Cấp cao" };
        static readonly string[] Types = {
            "Tất cả", "Quái thường", "Hiệu ứng", "Tuner", "Pendulum", "Nghi lễ",
            "Dung hợp", "Đồng bộ", "Xyz", "Link", "Phép nhanh", "Trang bị",
            "Phép sân", "Liên tục", "Phản công", "Phép thường", "Bẫy thường"
        };

        readonly Library db;
        readonly Prints prints;
        readonly string[] names, codes, index;
        readonly string[] themes, roles;
        readonly Dictionary<string,string> exact = new Dictionary<string,string>();
        readonly List<(string words, string token)> aliases = new List<(string, string)>();
        readonly int[] counts, priority, sortRank;
        readonly List<int> results = new List<int>();
        readonly List<int> main = new List<int>(), extra = new List<int>();
        readonly List<Deck> slots = new List<Deck>(), undo = new List<Deck>();
        readonly Dictionary<Deck, string> shelfIssues = new Dictionary<Deck, string>();
        readonly HashSet<int> pins = new HashSet<int>();
        readonly Dictionary<(string, int, int, bool), string> captions = new Dictionary<(string, int, int, bool), string>();
        readonly Dictionary<int, float> ellipsisWidths = new Dictionary<int, float>();
        float captionScale;

        Window modal, underneath;
        Action confirmed;
        string confirmTitle, confirmBody, confirmButton;
        string query = "", notice, issue;
        float noticeUntil;
        bool warning, readOnly, isEditor, onExtra, onShelf, fromDeck, flipped, dirty, blur;
        int page, deckPage, shelfPage, selected = -1;
        int tab, theme, role, type, order, monsters, spells, traps;
        bool pinsOnly, sourceVisible;
        int sourceSelection = -1;
        void ShowSource(bool show)
        {
            sourceVisible = show;
            sourceSelection = show ? selected : -1;
            flipped = false;
        }
        int affinity = -1;
        ArtFilter artFilter;
        int pendingCount, expandedCount, animatedCount, verifiedCount, countedRevision;
        Deck draft, saved;
        readonly GUIStyle[] inputStyles = new GUIStyle[6];
        public bool HasDraft => isEditor && dirty;
        int Columns => isEditor ? 4 : 6;
        int Capacity => Columns * 3;
        List<int> Rows => onExtra ? extra : main;
        List<int> Navigation => fromDeck ? Rows : results;
        int FilterCount => (theme > 0 ? 1 : 0) + (role > 0 ? 1 : 0) + (type > 0 ? 1 : 0) +
            (artFilter == ArtFilter.All ? 0 : 1) + (affinity >= 0 ? 1 : 0);

        readonly AlbumExamples examples;
        readonly Action<int> showExample;
        readonly Action openSeal;

        public CollectionRoom(Library db, Prints prints, AlbumExamples examples = null, Action<int> showExample = null, Action openSeal = null)
        {
            this.db = db;
            this.prints = prints;
            this.examples = examples;
            this.showExample = showExample;
            this.openSeal = openSeal;
            int n = db.cards.Length;
            names = new string[n];
            codes = new string[n];
            index = new string[n];
            priority = new int[n];
            sortRank = new int[n];
            counts = new int[n];
            var groups = new HashSet<string>(StringComparer.CurrentCulture);
            var jobs = new HashSet<string>(StringComparer.CurrentCulture);
            for (int i = 0; i < n; i++)
            {
                Entry c = db.cards[i];
                names[i] = Fold(c.Name);
                codes[i] = Fold(c.original.code).Replace(" ", "");
                string alias = db.Evidence(i).alias;
                if (!string.IsNullOrEmpty(alias))
                {
                    // "Tay trái" also matches the word for hand in X5's rules.
                    // A full old title, with or without "của", names one print.
                    string key = Fold(alias);
                    exact[key] = exact[key.Replace(" cua ", " ")] = "@id:" + codes[i];
                }
                groups.Add(c.theme);
                jobs.Add(c.role);
            }
            themes = Options(groups);
            roles = Options(jobs);
            foreach (var name in groups) exact[Fold(name)] = "@theme:" + name;
            foreach (var name in jobs) exact[Fold(name)] = "@role:" + name;
            var words = Resources.Load<TextAsset>("GameArt/search");
            string search = words.text;
            Resources.UnloadAsset(words);
            foreach (var row in search.Split('\n'))
            {
                string[] columns = row.Trim().Split('|');
                for (int i=1; i<columns.Length; i++) aliases.Add((" " + Fold(columns[i]) + " ", " @" + columns[0] + " "));
            }
        }

        int indexedCards, indexedRules, rulesLocale = -1;
        string[] localRules;
        void PrepareSearch(int batch)
        {
            // Search text includes the entire rule and recipe. A plain opening
            // needs only names, codes and the starting deck. Index the rest
            // in short batches, completing it immediately on a real search.
            int limit = Math.Min(indexedCards + batch, index.Length);
            while (indexedCards < limit)
            {
                int i = indexedCards++;
                Entry c = db.cards[i];
                index[i] = names[i] + " " + codes[i] + " " + FoldRule(string.Join(" ",
                    c.original.code, db.Evidence(i).meme, db.Evidence(i).alias, c.family_name, c.GroupNames, c.theme, c.role, c.title, c.text, c.recipe,
                    c.Kind, c.style, TypeLabel(c), c.tuner ? "tuner" : "", c.scale > 0 ? "pendulum con lắc" : ""));
            }
            // Keep one locale beside the stable Vietnamese index. The collection
            // persists when returning from Settings in a different language.
            if (rulesLocale != DuelLanguage.Current)
            {
                rulesLocale = DuelLanguage.Current;
                indexedRules = 0;
                localRules = DuelLanguage.Native ? null : new string[index.Length];
            }
            if (localRules == null) return;
            int end = Math.Min(indexedRules + batch, limit);
            while (indexedRules < end)
            {
                int id = indexedRules++;
                var c = db.cards[id];
                localRules[id] = FoldRule(string.Join(" ", DuelLanguage.Exact(c.text), DuelLanguage.Exact(c.recipe),
                    DuelLanguage.Exact(c.title), DuelLanguage.Exact(c.theme), DuelLanguage.Exact(c.role)));
            }
        }

        // Printed ATK or LP may contain grouping marks (2.000, 2,000).
        // Normalize both the pasted query and the effect being indexed.
        static readonly Regex Thousands = new Regex(@"(?<=\d)[.,](?=\d{3}(?!\d))");
        static string FoldRule(string text) => Fold(Thousands.Replace(text, ""));

        static string[] Options(IEnumerable<string> source)
        {
            var list = new List<string> { "Tất cả" };
            list.AddRange(source);
            list.Sort(1, list.Count - 1, StringComparer.CurrentCulture);
            return list.ToArray();
        }

        // Fold punctuation as well as accents. Keep a compact code so MM01 can find MM-01.
        static string Fold(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            var b = new StringBuilder(text.Length);
            bool space = false;
            foreach (char ch in text.Normalize(NormalizationForm.FormD))
            {
                // Most characters in a decomposed Vietnamese title are ASCII.
                if (ch < 128)
                {
                    bool upper = ch >= 'A' && ch <= 'Z';
                    if (!upper && (ch < 'a' || ch > 'z') && (ch < '0' || ch > '9'))
                    { space = b.Length > 0; continue; }
                    if (space) b.Append(' ');
                    space = false;
                    b.Append(upper ? (char)(ch + 32) : ch);
                    continue;
                }
                if (CharUnicodeInfo.GetUnicodeCategory(ch) == UnicodeCategory.NonSpacingMark) continue;
                if (!char.IsLetterOrDigit(ch)) { space = b.Length > 0; continue; }
                if (space) b.Append(' ');
                space = false;
                b.Append(ch == 'Đ' || ch == 'đ' ? 'd' : char.ToLowerInvariant(ch));
            }
            return b.ToString();
        }

        static string TypeLabel(Entry c)
        {
            switch (c.style)
            {
                case "fusion": return "Dung hợp";
                case "synchro": return "Đồng bộ";
                case "xyz": return "Xyz";
                case "link": return "Link";
                case "effect": return "Quái hiệu ứng";
                case "ritual": return c.Kind + " Nghi lễ";
                case "continuous": return c.Kind + " liên tục";
                case "counter": return "Bẫy phản công";
                case "quickplay": return "Phép nhanh";
                case "equip": return "Phép trang bị";
                case "field": return "Phép sân";
                default: return c.Kind + " thường";
            }
        }

        static bool HasType(Entry c, int pick)
        {
            switch (pick)
            {
                case 1: return c.kind == "monster" && c.style == "normal";
                case 2: return c.style == "effect";
                case 3: return c.tuner;
                case 4: return c.scale > 0;
                case 5: return c.style == "ritual";
                case 6: return c.style == "fusion";
                case 7: return c.style == "synchro";
                case 8: return c.style == "xyz";
                case 9: return c.style == "link";
                case 10: return c.style == "quickplay";
                case 11: return c.style == "equip";
                case 12: return c.style == "field";
                case 13: return c.style == "continuous";
                case 14: return c.style == "counter";
                case 15: return c.style == "normal" && c.kind == "spell";
                case 16: return c.style == "normal" && c.kind == "trap";
                default: return true;
            }
        }

        public void Open(int preset, Deck custom, bool editing = false)
        {
            modal = Window.None;
            sourceVisible = false;
            confirmed = null;
            blur = true;
            notice = null;
            order = 0;
            CountArt();
            ResetFilters();
            LoadAlbum();
            Deck start = db.decks[Mathf.Clamp(preset, 0, db.decks.Length - 1)];
            if (custom != null)
            {
                if (Compatible(custom)) start = custom;
                else Note("Bộ đã chọn có lá không hợp lệ. Đang xem bộ mẫu.", true);
            }
            LoadDeck(start, editing);
        }

        public bool Escape()
        {
            blur = true;
            if (modal == Window.Inspect && sourceVisible) { ShowSource(false); return true; }
            if (modal != Window.None)
            {
                modal = modal == Window.Confirm ? underneath : Window.None;
                confirmed = null;
                flipped = false;
                return true;
            }
            if (!isEditor) return false;
            if (dirty)
                Ask("Rời bàn sửa bộ?", "Các thay đổi chưa lưu sẽ bị bỏ. Bạn vẫn có thể quay lại sửa và lưu bộ.",
                    "Bỏ thay đổi", () => LoadDeck(saved, false));
            else LoadDeck(saved, false);
            return true;
        }

        void Note(string message, bool isWarning = false)
        {
            notice = message;
            warning = isWarning;
            noticeUntil = Time.unscaledTime + (isWarning ? 4.2f : 2.1f);
        }

        void LoadAlbum()
        {
            pins.Clear();
            slots.Clear();
            shelfIssues.Clear();
            readOnly = false;
            try
            {
                Album data = Journal.Read<Album>(FileKey);
                if (data == null)
                {
                    if (Journal.Has(FileKey)) throw new FormatException();
                    return;
                }
                if (data.pins == null && data.slots == null) throw new FormatException();
                var ids = new HashSet<string>(StringComparer.Ordinal);
                foreach (string key in data.pins ?? Array.Empty<string>())
                {
                    int id = db.Id(key);
                    if (id >= 0) pins.Add(id);
                    else throw new FormatException("Không nhận ra mã lá đã ghim.");
                }
                foreach (Deck deck in data.slots ?? Array.Empty<Deck>())
                {
                    if (deck == null || deck.main == null || deck.extra == null ||
                        string.IsNullOrEmpty(deck.id) || !ids.Add(deck.id))
                        throw new FormatException();
                    slots.Add(deck);
                }
            }
            catch (Exception e)
            {
                readOnly = true;
                Debug.LogWarning("Meme Duel • collection: " + e.Message);
                Note("Không đọc được tủ bài. Tệp cũ sẽ được giữ nguyên.", true);
            }
        }

        bool Store()
        {
            if (readOnly) { Note("Tủ bài đang ở chế độ chỉ đọc để giữ dữ liệu cũ.", true); return false; }
            try
            {
                var ids = new List<string>(pins.Count);
                foreach (int id in pins) ids.Add(db.cards[id].original.id);
                ids.Sort(StringComparer.Ordinal);
                string json = JsonUtility.ToJson(new Album { pins = ids.ToArray(), slots = slots.ToArray() });
                // Respect Journal.Read's size cap before replacing the last readable copy.
                if (Encoding.UTF8.GetByteCount(json) > 4 * 1024 * 1024)
                {
                    Note("Tủ bài đã đầy. Xóa một bộ cũ trước khi lưu.", true);
                    return false;
                }
                Journal.Store(FileKey, json);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("Meme Duel • collection: " + e.Message);
                Note("Không ghi được tủ bài. Thay đổi vẫn còn trên bàn sửa.", true);
                return false;
            }
        }

        void TogglePin()
        {
            if (selected < 0) return;
            int id = selected;
            bool add = pins.Add(id);
            if (!add) pins.Remove(id);
            if (!Store())
            {
                if (add) pins.Remove(id); else pins.Add(id);
                return;
            }
            if (pinsOnly)
            {
                int pos = results.IndexOf(id);
                Filter(true);
                if (!add && pos >= 0 && !fromDeck && results.Count > 0)
                    Select(results[Math.Min(pos, results.Count - 1)], false);
                if (selected < 0) modal = Window.None;
            }
        }

        void ResetFilters()
        {
            query = "";
            tab = theme = type = role = 0;
            affinity = -1;
            pinsOnly = false;
            artFilter = ArtFilter.All;
        }

        // A role or summon type is a filter when typed as a word. A Synchro recipe which
        // mentions Tuner, or a stat modifier which mentions Link, isn't a type match.
        string[] Keywords(string phrase)
        {
            if (phrase.Length==0) return Array.Empty<string>();
            if (phrase=="ke nhay mua" || phrase=="vu cong nguoi brazil") return new[] { "@seal" };
            // "Thắng" is a name. "Thang" alone is the scale filter.
            if (phrase=="thang" && query.Trim().Normalize().ToLowerInvariant()=="thắng")
                return new[] { "@thangName" };
            string compact = phrase.Replace(" ", "");
            if (Array.IndexOf(codes,compact)>=0) return new[] { "@id:" + compact };
            if (exact.TryGetValue(phrase, out var field)) return new[] { field };
            if (Array.IndexOf(names,phrase)>=0) return new[] { "@name:" + phrase };
            string q = " " + phrase + " ";
            foreach (var alias in aliases) q = q.Replace(alias.words, alias.token);
            return q.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        }

        bool HasWords(int id, string words) => index[id].Contains(words) ||
            localRules != null && localRules[id].Contains(words);

        bool Word(int id, string token, int number)
        {
            Entry c=db.cards[id];
            if (token.Length == 0 || token[0] != '@')
                return HasWords(id, token);
            switch(token)
            {
                case "@thangName": return c.Name.Normalize().ToLowerInvariant().Contains("thắng");
                case "@extra": return c.extra;
                case "@main": return !c.extra;
                case "@tuner": return c.tuner;
                case "@pendulum": return c.scale>0 && (number<0||number==c.scale);
                case "@seal": return db.Evidence(id).SealPiece;
                case "@monster": case "@spell": case "@trap": return token.Substring(1)==c.kind;
                case "@speed": return number<0 || c.speed==number;
                case "@scale": return c.scale>0 && (number<0||c.scale==number);
                case "@level": return c.kind=="monster" && c.style!="xyz" && c.style!="link" && (number<0||c.level==number);
                case "@rank": return c.style=="xyz" && (number<0||c.level==number);
                case "@atk": return c.kind=="monster" && (number<0?index[id].Contains("cong"):c.atk==number);
                case "@def": return c.kind=="monster" && c.style!="link" && (number<0?index[id].Contains("thu"):c.def==number);
                default:
                    if (token.StartsWith("@id:", StringComparison.Ordinal)) return codes[id]==token.Substring(4);
                    if (token.StartsWith("@name:", StringComparison.Ordinal)) return names[id]==token.Substring(6);
                    if (token.StartsWith("@theme:", StringComparison.Ordinal)) return c.theme==token.Substring(7);
                    if (token.StartsWith("@role:", StringComparison.Ordinal)) return c.role==token.Substring(6);
                    return c.style==token.Substring(1) && (number<0||c.level==number);
            }
        }

        bool Matches(int id, string[] tokens, string literal)
        {
            Entry c = db.cards[id];
            if (c.original.held || pinsOnly && !pins.Contains(id)) return false;
            if (affinity >= 0 && (id == affinity || c.Connection(db.cards[affinity]) == null)) return false;
            if (artFilter == ArtFilter.Verified && !prints.Matched(id) ||
                artFilter == ArtFilter.Pending && !prints.Pending(id) ||
                artFilter == ArtFilter.Expanded && !prints.Expanded(id) ||
                artFilter == ArtFilter.Animated && !SpotlightArt.Supports(db.cards[id].original.code)) return false;
            if (tab == 1 && c.kind != "monster" || tab == 2 && c.kind != "spell" ||
                tab == 3 && c.kind != "trap" || tab == 4 && !c.extra ||
                tab == 5 && counts[id] == 0) return false;
            if (theme > 0 && c.theme != themes[theme] || role > 0 && c.role != roles[role] ||
                !HasType(c, type)) return false;
            // An effect can literally say "destroy 1 monster" on a Spell.
            // Keep standalone type shortcuts, but accept the full effect too.
            if (literal != null && HasWords(id, literal)) return true;
            for (int i=0;i<tokens.Length;i++)
            {
                string word=tokens[i];
                int value=-1;
                if (i+1<tokens.Length && word[0]=='@' && word!="@monster" && word!="@spell" && word!="@trap" &&
                    int.TryParse(tokens[i+1],NumberStyles.None,CultureInfo.InvariantCulture,out int n))
                {
                    value=n;
                    ++i;
                }
                if (!Word(id,word,value)) return false;
            }
            return true;
        }

        void Filter(bool keep = false)
        {
            string phrase = query.Length == 0 ? "" : FoldRule(query);
            string code = phrase.Replace(" ", "");
            var tokens = Keywords(phrase);
            if (tokens.Length != 0) PrepareSearch(index.Length);
            string literal = tokens.Length > 1 &&
                Array.Exists(tokens, token => token.StartsWith("@", StringComparison.Ordinal)) &&
                Array.Exists(tokens, token => token.Length > 0 && char.IsLetter(token[0])) ? phrase : null;
            results.Clear();
            int Rank(int id)
            {
                if (code.Length == 0) return 0;
                if (codes[id] == code) return 0;
                if (names[id] == phrase) return 1;
                if (codes[id].StartsWith(code, StringComparison.Ordinal)) return 2;
                if (names[id].IndexOf(phrase, StringComparison.Ordinal) >= 0) return 3;
                return 4;
            }
            int Shelf(int id)
            {
                // Keep in-deck results first and avoid a screen of empty slots on
                // first open. Exact searches and the editable recipe keep their order.
                return (counts[id] == 0 ? 2 : 0) + (prints.Matched(id) ? 0 : 1);
            }
            int Compare(int a, int b)
            {
                int rank = sortRank[a].CompareTo(sortRank[b]);
                if (rank != 0) return rank;
                switch (order)
                {
                    case 0:
                        rank = priority[a].CompareTo(priority[b]);
                        break;
                    case 2: rank = string.CompareOrdinal(codes[a], codes[b]); break;
                    case 3: rank = db.cards[b].atk.CompareTo(db.cards[a].atk); break;
                    case 4: rank = db.cards[b].level.CompareTo(db.cards[a].level); break;
                }
                if (rank == 0) rank = string.CompareOrdinal(names[a], names[b]);
                return rank == 0 ? a.CompareTo(b) : rank;
            }
            // Reading the local art state or searching a title once per card keeps
            // sorting independent of disk state and the number of comparisons.
            bool byShelf = order == 0 && !isEditor && code.Length == 0;
            bool byPiece = order == 0 && tokens.Length == 1 && tokens[0] == "@seal";
            for (int i = 0; i < db.cards.Length; i++)
            {
                if (!Matches(i, tokens, literal)) continue;
                sortRank[i] = byShelf ? Shelf(i) : byPiece ? codes[i][1] : Rank(i);
                results.Add(i);
            }
            results.Sort(Compare);
            int at = keep ? results.IndexOf(selected) : -1;
            page = Math.Max(0, at) / Capacity;
            if (!(keep && fromDeck && Rows.Contains(selected)))
                Select(results.Count == 0 ? -1 : results[Math.Max(0, at)], false);
        }

        void Select(int id, bool deck)
        {
            selected = id;
            sourceVisible = false;
            fromDeck = deck;
            flipped = false;
            int pos = Navigation.IndexOf(id);
            if (pos >= 0)
            {
                if (deck) deckPage = pos / DeckRows;
                else page = pos / Capacity;
            }
        }

        void Browse(int delta)
        {
            int pos = Navigation.IndexOf(selected) + delta;
            if (pos >= 0 && pos < Navigation.Count) Select(Navigation[pos], fromDeck);
        }

        void SetPage(int next)
        {
            int max = Math.Max(0, (results.Count - 1) / Capacity);
            next = Mathf.Clamp(next, 0, max);
            if (next == page) return;
            page = next;
            Select(results[page * Capacity], false);
        }


        static string NewId() => "collection-" + Guid.NewGuid().ToString("N");

        bool Compatible(Deck deck)
        {
            if (deck?.main == null || deck.extra == null) return false;
            bool Valid(string key, bool aux)
            {
                int id = db.Id(key);
                return id >= 0 && db.cards[id].extra == aux;
            }
            return Array.TrueForAll(deck.main, key => Valid(key, false)) &&
                Array.TrueForAll(deck.extra, key => Valid(key, true));
        }

        void LoadDeck(Deck deck, bool edit)
        {
            // Start with a private snapshot. Editing a preset or cancelling must not mutate a match.
            var next = deck.Copy();
            foreach (var zone in new[] { next.main, next.extra })
                for (int i = 0; i < zone.Length; i++)
                    zone[i] = db.cards[db.Id(zone[i])].original.id;
            next.name = Clean(next.name ?? "", MaxName);
            isEditor = edit;
            saved = next.Copy();
            draft = next;
            dirty = false;
            onExtra = fromDeck = false;
            deckPage = 0;
            undo.Clear();
            CountDeck();
            Filter();            modal = Window.None;
            blur = true;
        }

        void CountDeck()
        {
            Array.Fill(priority, int.MaxValue);
            Array.Clear(counts, 0, counts.Length);
            main.Clear();
            extra.Clear();
            monsters = spells = traps = 0;
            foreach (var key in draft.main)
            {
                int id = db.Id(key);
                if (counts[id]++ == 0) main.Add(id);
                switch (db.cards[id].kind)
                {
                    case "monster": monsters++; break;
                    case "spell": spells++; break;
                    case "trap": traps++; break;
                }
            }
            foreach (var key in draft.extra)
            {
                int id = db.Id(key);
                if (counts[id]++ == 0) extra.Add(id);
            }
            for (int i = 0; i < main.Count; i++) priority[main[i]] = i;
            for (int i = 0; i < extra.Count; i++) priority[extra[i]] = i + main.Count;
            deckPage = Math.Min(deckPage, Math.Max(0, (Rows.Count - 1) / DeckRows));
            issue = DeckIssue(draft);
        }

        static string DeckIssue(Deck deck)
        {
            try { Engine.Validate(deck); return null; }
            catch (InvalidOperationException e)
            {
                // Give an actionable count for an unfinished main deck. Use
                // Rust's exact reason for limits, held prints and other errors.
                return deck.main.Length < 40 && deck.extra.Length <= 15
                    ? "Thiếu " + (40 - deck.main.Length) + " lá chính" : e.Message;
            }
            catch (System.IO.InvalidDataException e) { return e.Message; }
        }

        string ShelfIssue(Deck deck)
        {
            // Slots are immutable snapshots. Only validate the visible ones
            // once, and never persist the result across catalogue revisions.
            if (!shelfIssues.TryGetValue(deck, out var reason))
                shelfIssues[deck] = reason = DeckIssue(deck);
            return reason;
        }

        static bool Same(string[] a, string[] b)
        {
            if (a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
            return true;
        }

        void Changed()
        {
            dirty = draft.name != saved.name || !Same(draft.main, saved.main) || !Same(draft.extra, saved.extra);
        }

        bool CanAdd(int id, bool exchange)
        {
            if (id < 0 || db.cards[id].original.held || counts[id] >= db.cards[id].original.limit) return false;
            return exchange || (db.cards[id].extra ? draft.extra.Length < 15 : draft.main.Length < 40);
        }

        // Exchange is atomic and retains the card's original position in the list.
        void Edit(int remove, int add)
        {
            if (remove == add || remove >= 0 && counts[remove] == 0) return;
            bool aux = db.cards[remove >= 0 ? remove : add].extra;
            if (add >= 0 && (!CanAdd(add, remove >= 0) || db.cards[add].extra != aux)) return;
            var data = new List<string>(aux ? draft.extra : draft.main);
            int pos = remove < 0 ? data.Count : data.LastIndexOf(db.cards[remove].original.id);
            if (pos < 0) return;
            undo.Add(draft.Copy());
            if (undo.Count > 50) undo.RemoveAt(0);
            if (remove >= 0) data.RemoveAt(pos);
            if (add >= 0) data.Insert(pos, db.cards[add].original.id);
            if (aux != onExtra) deckPage = 0;
            onExtra = aux;
            if (aux) draft.extra = data.ToArray(); else draft.main = data.ToArray();
            CountDeck();
            Changed();
            if (tab == 5) Filter(true);
            if (fromDeck && (!Rows.Contains(selected) || add >= 0))
                Select(add >= 0 ? add : Rows.Count > 0 ? Rows[Math.Min(deckPage * DeckRows, Rows.Count - 1)] : remove,
                    add >= 0 || Rows.Count > 0);
            if (add >= 0) deckPage = Rows.IndexOf(add) / DeckRows;
            if (remove >= 0 && add >= 0)
                Note(db.cards[remove].original.code + "   →   " + db.cards[add].original.code);
        }

        void UndoEdit()
        {
            if (undo.Count == 0) return;
            int i = undo.Count - 1;
            var previous = undo[i];
            undo.RemoveAt(i);
            draft.main = previous.main;
            draft.extra = previous.extra;
            CountDeck();
            Changed();
            Filter(true);
        }

        string FreshName(string name)
        {
            string candidate = name;
            int n = 1;
            while (slots.Exists(d => string.Equals(d.name, candidate, StringComparison.OrdinalIgnoreCase)))
            {
                string suffix = " (" + (++n) + ")";
                candidate = Clean(name, MaxName - suffix.Length).TrimEnd() + suffix;
            }
            return candidate;
        }

        void SaveSlot(bool copy, bool replace = false)
        {
            if (string.IsNullOrWhiteSpace(draft.name)) { Note("Nhập tên bộ trước khi lưu.", true); return; }
            int at = copy ? -1 : slots.FindIndex(d => d.id == draft.id);
            Deck old = at < 0 ? null : slots[at];
            if (old != null && !replace && (old.name != saved.name ||
                !Same(old.main, saved.main) || !Same(old.extra, saved.extra)))
            {
                Ask("Ghi đè bản trong tủ?", "Bộ đã chọn và bộ trong tủ khác nhau. Chọn Hủy rồi Lưu bản sao để giữ cả hai.",
                    "Ghi đè", () => SaveSlot(false, true));
                return;
            }
            var next = draft.Copy();
            next.name = next.name.Trim();
            if (at < 0)
            {
                next.id = NewId();
                next.name = FreshName(next.name);
                slots.Add(next);
            }
            else slots[at] = next;
            if (!Store())
            {
                if (at < 0) slots.RemoveAt(slots.Count - 1); else slots[at] = old;
                return;
            }
            if (old != null) shelfIssues.Remove(old);
            shelfIssues[next] = issue;
            draft = next.Copy();
            saved = next.Copy();
            dirty = false;
            undo.Clear();
            Note(issue == null ? "Đã lưu vào tủ bài" : "Đã lưu bản nháp. Hoàn thiện bộ để thi đấu.");
        }

        void Choose(Action<Deck> choose)
        {
            if (string.IsNullOrWhiteSpace(draft.name)) { Note("Đặt tên bộ trước khi vào trận.", true); return; }
            Deck chosen = draft.Copy();
            chosen.name = chosen.name.Trim();
            // A preset ID tells the lobby to use the stock list, including the stock name.
            Deck preset = Array.Find(db.decks, d => d.id == chosen.id);
            if (string.IsNullOrWhiteSpace(chosen.id) || preset != null &&
                (chosen.name != preset.name || !Same(chosen.main, preset.main) || !Same(chosen.extra, preset.extra)))
                chosen.id = NewId();
            try { Engine.Validate(chosen); }
            catch (Exception e) { Note(e.Message, true); return; }
            choose(chosen);
        }

        void Ask(string title, string message, string action, Action accept)
        {
            underneath = modal;
            modal = Window.Confirm;
            confirmTitle = title;
            confirmBody = message;
            confirmButton = action;
            confirmed = accept;
            blur = true;
        }

        void RequestDeck(Deck deck)
        {
            if (!Compatible(deck))
            {
                Note("Bộ cũ chứa lá không hợp lệ. Dữ liệu trong tủ vẫn được giữ.", true);
                return;
            }
            void OpenDraft()
            {
                ResetFilters();
                order = 0;
                LoadDeck(deck, true);
            }
            if (dirty) Ask("Đổi bộ đang sửa?", "Mở bộ khác sẽ bỏ thay đổi chưa lưu trong “" + draft.name + "”.",
                "Mở bộ khác", OpenDraft);
            else OpenDraft();
        }

        void DeleteSlot(Deck deck)
        {
            Ask("Xóa bộ đã lưu?", "Xóa “" + deck.name + "” khỏi tủ bài trên máy này. Bộ bạn đã chọn để đấu vẫn được giữ.",
                "Xóa bộ", () =>
                {
                    int at = slots.IndexOf(deck);
                    if (at < 0) return;
                    slots.RemoveAt(at);
                    if (!Store()) slots.Insert(at, deck);
                    else
                    {
                        shelfIssues.Remove(deck);
                        shelfPage = Math.Min(shelfPage, Math.Max(0, (slots.Count - 1) / ShelfSize));
                        Note("Đã xóa bộ khỏi tủ bài");
                    }
                });
        }


        public void Draw(Action exit, Action<Deck> choose, Action<int> openFraming = null)
        {
            RefreshFraming();
            if (blur) { GUI.FocusControl(null); blur = false; }
            bool blocked = G.Block;
            if (!blocked) Keys();
            G.Block = blocked || modal != Window.None;
            Background();
            Header(exit);
            Preview(openFraming);
            Gallery();
            if (isEditor) Editor(choose);
            G.Block = blocked;
            if (modal != Window.None)
            {
                Box(R(0, 0, 1600, 900), C(0x020719, .89f));
                switch (modal)
                {
                    case Window.Inspect: Inspect(openFraming); break;
                    case Window.Filter: Filters(); break;
                    case Window.Shelf: Shelf(); break;
                    case Window.Confirm: Confirm(); break;
                    case Window.Sample: SamplePanel(); break;
                }
            }
            if (notice != null && Time.unscaledTime < noticeUntil)
            {
                // Keep undo and all adjacent header actions live and fully visible.
                var r = isEditor && modal == Window.None ? R(568, 14, 337, 60) : R(97, 12, affinity >= 0 ? 258 : 363, 63);
                Border(r, Ink, warning ? Warning : Mint, 10, 2);
                Text(Inset(r, 6), notice, 16, Ivory, Face.Bold, TextAnchor.MiddleCenter, true, 11);
            }
        }

        void Keys()
        {
            var e = Event.current;
            if (e.type != EventType.KeyDown) return;
            if (modal == Window.Sample)
            {
                if (e.keyCode == KeyCode.LeftArrow) sampleAt = Math.Max(0, sampleAt - 1);
                else if (e.keyCode == KeyCode.RightArrow) sampleAt = Math.Min(sample.Length - 1, sampleAt + 1);
                else return;
                e.Use();
                return;
            }
            if (modal != Window.None && modal != Window.Inspect) return;
            string field = GUI.GetNameOfFocusedControl();
            if (field == SearchField || field == NameField)
            {
                if (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter)
                {
                    GUI.FocusControl(null);
                    e.Use();
                }
                return;
            }
            switch (e.keyCode)
            {
                case KeyCode.LeftArrow: Browse(-1); break;
                case KeyCode.RightArrow: Browse(1); break;
                case KeyCode.PageUp: SetPage(page - 1); break;
                case KeyCode.PageDown: SetPage(page + 1); break;
                case KeyCode.Return:
                case KeyCode.KeypadEnter:
                    if (selected >= 0) modal = modal == Window.Inspect ? Window.None : Window.Inspect;
                    break;
                case KeyCode.F: TogglePin(); break;
                case KeyCode.Z:
                    if (!e.control || !isEditor || modal != Window.None) return;
                    UndoEdit();
                    break;
                case KeyCode.S:
                    if (!e.control || !isEditor || modal != Window.None) return;
                    SaveSlot(false);
                    break;
                default: return;
            }
            e.Use();
        }

        static void Background()
        {
            Box(R(0, 0, 1600, 900), Backdrop);
            Box(R(0, 0, 1600, 88), Night);
            Box(R(0, 87, 1600, 2), Rail);
            Box(R(0, 87, 470, 3), Mint);
            if (Event.current.type != EventType.Repaint) return;
            for (int i = 0; i < 13; i++)
                Line(495 + i * 13, 0, 453 + i * 13, 87, Alpha(Sky, .11f - .007f * i), 7);
        }

        void Header(Action exit)
        {
            var back = R(28, 20, 54, 49);
            Border(back, Hot(back) ? Rail : Card, Hot(back) ? Mint : Thin, 9);
            Chevron(back.center, -1, Ivory, 9);
            if (Hit(back, "Quay lại") && !Escape()) exit();
            Picture(R(100, 19, 51, 51), Tile("mark"));
            Text(R(164, 7, 302, 69), isEditor ? "SỬA BỘ BÀI" : "KHO BÀI", 37, Ivory, Face.Smash);
            if (!isEditor)
            {
                if (affinity < 0) Mid(R(360, 22, 102, 43), db.Playable + " LÁ", 18, Mint);
                float left = affinity < 0 ? 470 : 566;
                ArtFilters(R(left, 19, 967 - left, 48));
                DrawSampleButton();
                if (Button(R(1350, 19, 222, 48), "SỬA BỘ", Sun, true, 20, true))
                {
                    isEditor = true;
                    Filter(true);
                }
            }
            else
            {
                Right(R(570, 23, 326, 40), dirty ? "Chưa lưu thay đổi" : "Đang sửa trên bản riêng",
                    16, dirty ? Sun : Pale, Face.Plain);
                if (Button(R(920, 19, 199, 48), "Hoàn tác", null, undo.Count > 0)) UndoEdit();
                if (Button(R(1350, 19, 222, 48), "Lưu bản sao", null, !readOnly)) SaveSlot(true);
            }
            if (affinity >= 0 && Button(R(365, 19, 193, 48), "Cùng " + db.cards[affinity].original.code + "  ×", Mint, true, 16))
            {
                affinity = -1;
                Filter(true);
            }
            if (Button(R(1135, 19, 200, 48), "Tủ bộ bài"))
            {
                onShelf = slots.Count > 0;
                shelfPage = 0;
                modal = Window.Shelf;
            }
        }

        // TextField counts UTF-16 units. Pasting at the limit must not leave a split surrogate.
        static string Clean(string value, int limit)
        {
            if (value.Length > limit) value = value.Substring(0, limit);
            for (int i = 0; i < value.Length; i++)
            {
                if (char.IsSurrogatePair(value, i)) { i++; continue; }
                if (char.IsSurrogate(value[i]) || char.IsControl(value[i])) value = value.Remove(i--, 1);
            }
            return value;
        }

        string InputField(Rect r, string value, string control, string hint, int limit)
        {
            int script = DuelLanguage.Script(value);
            var searchStyle = inputStyles[script];
            if (searchStyle == null)
            {
                inputStyles[script] = searchStyle = new GUIStyle(TextStyle(17, Face.Plain, TextAnchor.MiddleLeft, false, script));
                searchStyle.normal.textColor = searchStyle.focused.textColor = Ivory;
            }
            bool focused = !G.Block && GUI.GetNameOfFocusedControl() == control;
            Border(r, Night, focused ? Mint : Hot(r) ? Sky : Rail, 9, focused ? 2 : 1);
            bool search = control == SearchField;
            if (search)
            {
                float x = r.x + 21, y = r.center.y - 2;
                Border(R(x - 8, y - 8, 16, 16), Night, focused ? Mint : Pale, 8, 2);
                Line(x + 5, y + 5, x + 12, y + 12, focused ? Mint : Pale, 2);
            }
            float start = search ? 43 : 12;
            Rect field = R(r.x + start, r.y + 4, r.width - start - (search ? 39 : 12), r.height - 8);
            if (G.Block) Text(field, value, 17, Ivory, verbatim: true);
            else
            {
                GUI.SetNextControlName(control);
                string input = GUI.TextField(field, value, limit, searchStyle);
                if (input != value) value = Clean(input, limit);
            }
            if (!focused && string.IsNullOrEmpty(value)) Text(field, hint, 16, Pale, Face.Plain, TextAnchor.MiddleLeft, false, 13);
            if (search && value.Length > 0)
            {
                Rect clear = R(r.xMax - 38, r.y + 4, 34, r.height - 8);
                Cross(clear.center, Hot(clear) ? Warning : Pale);
                if (Hit(clear, "Xóa tìm kiếm")) return "";
            }
            return value;
        }

        static void Cross(Vector2 at, Color c)
        {
            Line(at.x - 6, at.y - 6, at.x + 6, at.y + 6, c, 2.6f);
            Line(at.x + 6, at.y - 6, at.x - 6, at.y + 6, c, 2.6f);
        }

        static string CardStats(Entry c)
        {
            string stats;
            if (c.kind == "monster")
            {
                stats = (c.style == "xyz" ? "Hạng " : c.style == "link" ? "Link " : "Cấp ") + c.level +
                    "     Công " + c.atk + (c.style == "link" ? "" : "     Thủ " + c.def);
                if (c.tuner) stats += "     Tuner";
                if (c.scale > 0) stats += "     Thang " + c.scale;
            }
            else stats = "Tốc độ " + c.speed;
            return stats;
        }

        static Color Tone(Entry c)
        {
            if (c.kind == "spell") return Mint;
            if (c.kind == "trap") return Candy;
            if (c.style == "link" || c.style == "synchro") return Sky;
            if (c.extra || c.style == "ritual") return Violet;
            return Sun;
        }

        void Artwork(Rect r, int id) => prints.Artwork(r,id);

        void Print(Rect rect, int id, bool reference = false)
        {
            if (Event.current.type != EventType.Repaint) return;
            Box(R(rect.x + 4, rect.y + 7, rect.width, rect.height), C(0x010616, .72f), rect.width * .055f);
            if(reference)Picture(rect,prints.Reference(id),null,rect.width*.055f);
            else prints.DrawFace(rect,id,rect.width*.055f);
        }

        // A translated CJK subtitle stays in one piece. In the narrow grid,
        // skip measuring the suffix when the primary label already fills it.
        // Detail, deck names and the search index keep the source string.
        internal static int Subtitle(string text)
        {
            for (int i = 2; i < text.Length; i++)
                if (text[i] >= '\u3400' && text[i] <= '\u9fff' && char.IsWhiteSpace(text[i - 1]))
                    return i;
            return -1;
        }

        // Mono's StringInfo already protects base + accent and surrogate
        // pairs. Also keep emoji joined by ZWJ, modifiers and flag pairs whole.
        internal static int[] LabelStops(string text, out int count)
        {
            int[] stops = StringInfo.ParseCombiningCharacters(text);
            count = 0;
            int flags = 0;
            for (int i = 0; i < stops.Length; i++)
            {
                int at = stops[i];
                int code = char.IsSurrogatePair(text, at) ? char.ConvertToUtf32(text, at) : text[at];
                bool flag = code >= 0x1f1e6 && code <= 0x1f1ff;
                bool join = code == 0x200d || (at > 0 && text[at - 1] == '\u200d') ||
                            (code >= 0x1f3fb && code <= 0x1f3ff) ||
                            (code >= 0xfe00 && code <= 0xfe0f) || (flag && flags % 2 == 1);
                if (!join || count == 0) stops[count++] = at;
                flags = flag ? flags + 1 : 0;
            }
            return stops;
        }

        string Caption(string text, int size, int width, bool card = true)
        {
            if (Event.current.type != EventType.Repaint || string.IsNullOrEmpty(text)) return "";
            if (captionScale != G.Scale)
            {
                captionScale = G.Scale;
                captions.Clear();
                ellipsisWidths.Clear();
            }
            var key = (text, size, width, card);
            if (captions.TryGetValue(key, out var cached)) return cached;
            int sub = card ? Subtitle(text) : -1;
            if (sub > 0)
            {
                string primary = text.Substring(0, sub).TrimEnd();
                float extent = Width(primary, size, Face.Bold);
                if (extent <= width)
                {
                    // Prefer a complete alternate name to a clipped translation.
                    bool room = extent + (text.Length - sub) * size <= width;
                    return captions[key] = room && Width(text, size, Face.Bold) <= width ? text : primary;
                }
                text = primary;
            }
            else if (Width(text, size, Face.Bold) <= width) return captions[key] = text;
            int[] stops = LabelStops(text, out int count);
            int lo = 0, hi = count - 1;
            if (!ellipsisWidths.TryGetValue(size, out float ellipsis))
                ellipsisWidths[size] = ellipsis = Width("…", size, Face.Bold);
            if (ellipsis > width) return captions[key] = "";
            while (lo < hi)
            {
                int n = (lo + hi + 1) / 2;
                string candidate = text.Substring(0, stops[n]).TrimEnd() + "…";
                if (Width(candidate, size, Face.Bold) <= width) lo = n;
                else hi = n - 1;
            }
            return captions[key] = text.Substring(0, stops[lo]).TrimEnd() + "…";
        }

        void NavigationBar(Rect r)
        {
            int at = Navigation.IndexOf(selected);
            if (Arrow(R(r.x, r.y, r.height, r.height), -1, at > 0)) Browse(-1);
            if (Arrow(R(r.xMax - r.height, r.y, r.height, r.height), 1, at >= 0 && at + 1 < Navigation.Count)) Browse(1);
            if (selected < 0) return;
            var c = db.cards[selected];
            float available = r.width - r.height * 2 - 4;
            float left = r.x + r.height + 2;
            string grade = c.original.rarity;
            Color paper = grade == "UR" ? Sun : grade == "SR" ? Sky : grade == "R" ? Mint : Pale;
            var tag = R(left + 10, r.center.y - 14, 41, 28);
            Border(tag, C(0x0b1533), paper, 7);
            Mid(tag, grade, 16, paper, Face.Smash);
            Mid(R(left + 58, r.y, available - 62, r.height),
                c.original.code + "   /   " + c.family_name, 17, Tone(c), Face.Bold, 11);
        }

        void CountArt()
        {
            countedRevision = prints.ArtRevision;
            pendingCount = expandedCount = animatedCount = verifiedCount = 0;
            for (int i = 0; i < db.cards.Length; i++)
            {
                if (db.cards[i].original.held) continue;
                if (prints.Matched(i)) verifiedCount++;
                if (prints.Pending(i)) pendingCount++;
                if (prints.Expanded(i)) expandedCount++;
                if (SpotlightArt.Supports(db.cards[i].original.code)) animatedCount++;
            }
        }

        string ArtLabel(int id)
        {
            if (db.cards[id].original.held) return "Chờ duyệt";
            if (prints.NeedsRepair(id)) return "Cần lưu lại";
            if (prints.Customized(id)) return prints.IsPrivate(id) ? "Ảnh riêng" : "Đã căn";
            if (prints.Pending(id)) return "Chờ ảnh";
            return prints.Expanded(id) ? "Mở rộng" : null;
        }

        internal void AnimatedArt()
        {
            artFilter = ArtFilter.Animated;
            Filter();
        }

        void ArtFilters(Rect row)
        {
            float width = (row.width - 24) / 4;
            ArtOption(R(row.x, row.y, width, row.height), ArtFilter.Pending, "Chờ ảnh", pendingCount, Sun);
            ArtOption(R(row.x + width + 8, row.y, width, row.height), ArtFilter.Expanded, "Mở rộng", expandedCount, Sky);
            ArtOption(R(row.x + 2 * (width + 8), row.y, width, row.height), ArtFilter.Animated, "Tranh động", animatedCount, Mint);
            ArtOption(R(row.x + 3 * (width + 8), row.y, width, row.height), ArtFilter.Verified, "Đã khớp", verifiedCount, Mint);
        }

        void ArtOption(Rect r, ArtFilter option, string title, int count, Color color)
        {
            bool active = artFilter == option;
            if (!Button(r, title + "  " + count, active ? color : (Color?)null, active || count > 0, 16)) return;
            artFilter = active ? ArtFilter.All : option;
            Filter();
        }

        void FrameButton(Rect r, Action<int> openFraming)
        {
            if (!Button(r, "Căn ảnh", null, openFraming != null, 16)) return;
            openFraming(selected);
        }

        // The framing dialog may finish after this Draw call. Keep counts and active filters current.
        void RefreshFraming()
        {
            if (countedRevision == prints.ArtRevision) return;
            CountArt();
            Filter(true);
        }

        void Preview(Action<int> openFraming)
        {
            float w = isEditor ? 346 : 442;
            Rect panel = R(28, 108, w, 764);
            Border(panel, Slab, Rail, 16);
            NavigationBar(R(42, 120, w - 28, 36));
            if (selected < 0)
            {
                float emptyWidth = isEditor ? 284 : 355;
                var empty = R(panel.center.x - emptyWidth / 2, 166, emptyWidth, emptyWidth * Ratio);
                Print(empty, -1);
                Mid(R(40, empty.yMax + 20, w - 24, 40), "Chọn một lá để xem", 17, Pale);
                return;
            }
            float width = isEditor ? 158 : 205;
            Rect image = R(44, 168, width, width * Ratio);
            Entry c = db.cards[selected];
            if (Hot(image)) Box(Inset(image, -3), Tone(c), 19);
            Print(image, selected);
            if (Hit(image, "Phóng to " + c.original.code)) { flipped = false; modal = Window.Inspect; }
            PreviewDetails(image, panel, c);
            float buttons = isEditor ? 695 : 812;
            float half = (w - 46) / 2;
            bool direct = !isEditor && examples != null && examples.Has(selected) && showExample != null;
            float widthButton = direct ? 88 : (w - 54) / 3;
            float x = 45;
            if (direct)
            {
                if (Button(R(x, buttons, 124, 42), "Xem trên sân", Sun, true, 15))
                {
                    flipped = false;
                    modal = Window.Inspect;
                    showExample(selected);
                    return;
                }
                x += 130;
            }
            float offset = widthButton + (direct ? 6 : 10);
            if (Button(R(x, buttons, widthButton, 42), "Phóng to", null, true, 16)) { flipped = false; modal = Window.Inspect; }
            FrameButton(R(x + offset, buttons, widthButton, 42), openFraming);
            PinButton(R(x + 2 * offset, buttons, widthButton, 42));
            if (isEditor && selected >= 0)
            {
                Mid(R(44, 746, w - 32, 31),
                    (db.cards[selected].extra ? "Bộ phụ" : "Bộ chính") + "   ·   Đã có " + counts[selected] + " bản", 16, Pale);
                if (Button(R(45, 782, half, 44), "− Bớt", null, counts[selected] > 0)) Edit(selected, -1);
                if (Button(R(57 + half, 782, half, 44), "+ Thêm", Mint, CanAdd(selected, false))) Edit(-1, selected);
                if (selected < 0) return;
                string message = CanAdd(selected, false) ? "Thêm vào đúng bộ của lá" :
                    counts[selected] >= db.cards[selected].original.limit ? "Đủ số bản cho phép" : "Bộ đầy. Dùng nút Đổi bên phải";
                Mid(R(41, 831, w - 26, 31), message, 14, Pale, Face.Plain, 11);
            }
        }

        void PinButton(Rect r)
        {
            bool pinned = pins.Contains(selected);
            if (Button(r, pinned ? "Bỏ ghim" : "Ghim lá", pinned ? Sun : (Color?)null, !readOnly, 16)) TogglePin();
        }

        void Gallery()
        {
            float x = isEditor ? 394 : 492;
            float width = isEditor ? 674 : 1080;
            float end = x + width;
            string q = InputField(R(x, 108, width - 409, 47), query, SearchField,
                isEditor ? "Tên, mã, hiệu ứng" : "Tìm tên, mã, hệ hoặc hiệu ứng", 70);
            if (q != query) { query = q; Filter(); }
            if (Button(R(end - 397, 108, 138, 47), Orders[order], null, true, 16))
            {
                order = (order + 1) % Orders.Length;
                Filter();
            }
            if (Button(R(end - 248, 108, 102, 47), FilterCount == 0 ? "Bộ lọc" : "Lọc (" + FilterCount + ")",
                FilterCount > 0 ? Sky : (Color?)null, true, 16)) modal = Window.Filter;
            if (Button(R(end - 135, 108, 135, 47), "Đã ghim " + pins.Count, pinsOnly ? Sun : (Color?)null, true, 16))
            {
                pinsOnly = !pinsOnly;
                Filter();
            }
            float slot = (width + 8) / Tabs.Length;
            for (int i = 0; i < Tabs.Length; i++)
                if (Tab(R(x + slot * i, 169, slot - 8, 40), Tabs[i], i == tab)) { tab = i; Filter(); }

            float cell = (width + 11) / Columns;
            var area = R(x, 223, width, 580);
            int pages = Math.Max(1, (results.Count + Capacity - 1) / Capacity);
            SetPage(Scroll(area, page, pages));
            if (results.Count == 0)
            {
                Border(area, Night, Rail, 13);
                Picture(R(area.center.x - 38, 395, 76, 76), Tile("mark"));
                Mid(R(x, 481, width, 44), pinsOnly && pins.Count == 0 ? "Chưa ghim lá nào" : "Không tìm thấy lá phù hợp", 23, Ivory);
                string hint = pinsOnly && pins.Count == 0 ? "Bỏ lọc Đã ghim rồi nhấn chuột phải vào lá yêu thích." :
                    "Thử tên ngắn hơn, mã lá hoặc bỏ bớt bộ lọc.";
                Mid(R(x, 533, width, 36), hint, 16, Pale, Face.Plain, 12);
            }
            for (int k = 0; k < Capacity && page * Capacity + k < results.Count; k++)
            {
                int id = results[page * Capacity + k];
                Rect r = R(x + k % Columns * cell, 224 + k / Columns * 195, cell - 11, 184);
                TileCard(r, id);
            }
            PrepareNextGrid((int)(cell - 11) - 13);
            float center = area.center.x;
            int lo = results.Count == 0 ? 0 : page * Capacity + 1;
            int hi = Math.Min((page + 1) * Capacity, results.Count);
            Text(R(x, 819, width / 2 - 121, 43), lo + "–" + hi + "  /  " + results.Count + " lá", 16, Pale, Face.Bold);
            SetPage(Page(R(center - 103, 818, 206, 43), page, pages));
            bool active = tab != 0 || FilterCount > 0 || pinsOnly || query.Length != 0;
            if (Button(R(end - 152, 818, 152, 43), "Xóa bộ lọc", null, active, 15)) { ResetFilters(); Filter(); }
        }

        int lastGrid = -1, lastPaint = -1, direction = 1, settled, nextThumb;
        bool prepareFirst;
        int firstOnGrid = -1, nextGridStart = -1;

        // Use the reader's pause to prepare just one adjacent page in the
        // current direction. Never do speculative work on a fast scroll, a
        // hidden gallery, or for private images. A miss still paints normally.
        void PrepareNextGrid(int width)
        {
            if (Event.current.type != EventType.Repaint || isEditor || G.Block ||
                modal != Window.None || results.Count == 0 || 132 * G.Scale > 224) return;
            int frame = Time.frameCount;
            if (lastPaint == frame) return;
            int first = page * Capacity;
            if (first >= results.Count) return;
            if (lastGrid != page) direction = lastGrid <= page ? 1 : -1;
            int start = first + direction * Capacity;
            if (start >= results.Count || start < 0) start = first - direction * Capacity;
            if (start < 0 || start >= results.Count) return;
            if (lastPaint != frame - 1 || lastGrid != page || firstOnGrid != results[first] ||
                nextGridStart != results[start])
            {
                settled = frame;
                prepareFirst = true;
                nextThumb = start;
                lastGrid = page;
                firstOnGrid = results[first];
                nextGridStart = results[start];
            }
            lastPaint = frame;
            if (frame - settled < 2) return;
            PrepareSearch(DuelLanguage.Native ? 24 : 12);
            int end = Math.Min(results.Count, start + Capacity);
            if (prepareFirst && !prints.Preparing)
            {
                // Only the selected card needs a full print in the side panel.
                prepareFirst = false;
                prints.PrepareFace(results[start]);
            }
            if (prints.PreviewUploaded) return;
            for (int i = 0; i < 4 && nextThumb < end; i++)
            {
                int id = results[nextThumb++];
                prints.TryThumbnail(id, 132 * G.Scale, out _, true);
                Caption(db.cards[id].Name, 14, width);
            }
        }

        void TileCard(Rect r, int id)
        {
            bool active = id == selected;
            bool hover = Hot(r);
            Entry c = db.cards[id];
            Border(r, active ? C(0x183754) : hover ? Card : Slab,
                active ? Mint : hover ? Sky : Rail, 10, active ? 3 : 1);
            var art = R(r.center.x - 66, r.y + 7, 132, 132);
            Artwork(art, id);
            Box(R(art.x, art.yMax, art.width, 2), Tone(c));
            Mid(R(r.x + 6, r.y + 142, r.width - 12, 21), Caption(c.Name, 14, (int)r.width - 13), 14, Ivory);
            float edge = r.xMax - 11;
            if (counts[id] != 0)
            {
                Right(R(edge - 26, r.y + 161, 26, 20), "×" + counts[id], 13, Mint);
                edge -= 25;
            }
            if (pins.Contains(id)) { Diamond(edge - 6, r.y + 171, 8, Sun); edge -= 17; }
            string status = ArtLabel(id);
            if (status != null)
            {
                Right(R(edge - 51, r.y + 161, 51, 20), status, 11,
                    prints.PrivateArt(id) ? Sun : prints.Customized(id) ? Mint : prints.Pending(id) ? Sun : Sky, Face.Bold, 10);
                edge -= 54;
            }
            Text(R(r.x + 10, r.y + 161, edge - r.x - 10, 20), c.original.code, 12, Tone(c),
                Face.Bold, TextAnchor.MiddleLeft, false, 9);
            if (Hit(r, c.original.code))
            {
                if (active) { flipped = false; modal = Window.Inspect; }
                else Select(id, false);
            }
            if (Hit(r, null, false, 1))
            {
                Select(id, false);
                TogglePin();
            }
        }


        void Editor(Action<Deck> choose)
        {
            Border(R(1088, 108, 484, 764), Slab, Rail, 16);
            string value = InputField(R(1104, 124, 264, 43), draft.name, NameField, "Tên bộ bài", MaxName);
            if (value != draft.name) { draft.name = value; Changed(); }
            if (Button(R(1380, 124, 176, 43), DrawFive, null, issue == null, 16)) DealSample();
            if (Tab(R(1104, 179, 221, 42), "Bộ chính   " + draft.main.Length + "/40", !onExtra)) DeckTab(false);
            if (Tab(R(1335, 179, 221, 42), "Bộ phụ   " + draft.extra.Length + "/15", onExtra)) DeckTab(true);
            string summary = onExtra ? "Dung hợp   /   Đồng bộ   /   Xyz   /   Link" :
                monsters + " Quái      " + spells + " Phép      " + traps + " Bẫy";
            Mid(R(1104, 223, 452, 34), summary, 15, Pale, Face.Bold, 12);

            int pages = Math.Max(1, (Rows.Count + DeckRows - 1) / DeckRows);
            var list = R(1104, 258, 452, 409);
            deckPage = Scroll(list, deckPage, pages);
            if (Rows.Count == 0)
            {
                Border(list, Night, Rail, 11);
                Mid(R(1116, 423, 428, 41), onExtra ? "Chưa có lá bộ phụ" : "Bắt đầu bằng lá bạn thích", 22, Ivory);
                Mid(R(1116, 470, 428, 35), "Chọn lá trong kho rồi nhấn + Thêm.", 16, Pale, Face.Plain);
            }
            for (int k = 0; k < DeckRows && deckPage * DeckRows + k < Rows.Count; k++)
            {
                int id = Rows[deckPage * DeckRows + k];
                if (DeckRow(R(1104, 258 + k * 59, 452, 53), id)) break;
            }
            deckPage = Page(R(1230, 677, 200, 35), deckPage, pages);
            bool named = !string.IsNullOrWhiteSpace(draft.name);
            bool ready = named && issue == null;
            Mid(R(1105, 717, 450, 39), ready ? "Bộ hợp lệ" : named ? issue : "Nhập tên để lưu bộ",
                18, ready ? Mint : Warning, Face.Bold, 12);
            string hint = Rows.Count == 0 ? "Bạn có thể lưu bộ chưa đủ lá để sửa tiếp." :
                selected >= 0 && db.cards[selected].extra != onExtra ?
                "Chọn đúng bộ chính hoặc bộ phụ để đổi lá." : "Chọn lá trong kho, nhấn Đổi ở dòng cần thay.";
            Mid(R(1105, 757, 450, 32), hint, 15, Pale, Face.Plain, 12);
            if (Button(R(1104, 803, 194, 49), ready ? "Lưu bộ" : "Lưu nháp", null, named && !readOnly)) SaveSlot(false);
            if (Button(R(1310, 803, 246, 49), "DÙNG BỘ NÀY", Mint, ready, 19, true)) Choose(choose);
        }

        void DeckTab(bool aux)
        {
            if (onExtra == aux) return;
            onExtra = aux;
            deckPage = 0;
            if (fromDeck)
            {
                if (Rows.Count > 0) Select(Rows[0], true);
                else Select(results.Count > 0 ? results[page * Capacity] : -1, false);
            }
        }

        bool DeckRow(Rect r, int id)
        {
            Entry c = db.cards[id];
            bool active = id == selected;
            var left = R(r.x, r.y, 267, r.height);
            Border(r, active ? C(0x153a50) : Hot(left) ? Card : Night, active ? Mint : Rail, 8);
            Artwork(R(r.x + 7, r.y + 6, 41, 41), id);
            Text(R(r.x + 59, r.y + 3, 204, 23), Caption(c.Name, 15, 203), 15, Ivory, Face.Bold);
            Text(R(r.x + 59, r.y + 26, 121, 23), c.original.code, 14, Tone(c), Face.Bold);
            Right(R(r.x + 164, r.y + 26, 89, 23), "×" + counts[id] + " / " + c.original.limit, 14, Pale);
            if (Hit(left, "Xem " + c.original.code))
            {
                if (active && fromDeck) { flipped = false; modal = Window.Inspect; }
                else Select(id, true);
            }
            if (Button(R(r.x + 267, r.y + 7, 39, 37), "−", null, true, 21)) { Edit(id, -1); return true; }
            if (Button(R(r.x + 314, r.y + 7, 39, 37), "+", null, CanAdd(id, false), 21))
            { Edit(-1, id); return true; }
            bool exchange = id != selected && CanAdd(selected, true) && db.cards[selected].extra == onExtra;
            if (!Button(R(r.x + 361, r.y + 7, 84, 37), "Đổi", exchange ? Sky : (Color?)null, exchange, 15)) return false;
            Edit(id, selected);
            return true;
        }


        void CloseButton(Rect panel)
        {
            var close = R(panel.xMax - 61, panel.y + 22, 40, 40);
            bool hover = Hot(close);
            Border(close, hover ? Rail : Card, hover ? Mint : Thin, 8);
            Cross(close.center, hover ? Mint : Ivory);
            if (Hit(close, "Đóng") || !panel.Contains(Mouse) && Hit(R(0, 0, 1600, 900))) Escape();
        }

        void Inspect(Action<int> openFraming)
        {
            if (selected < 0) { modal = Window.None; return; }
            var panel = R(172, 38, 1256, 824);
            Border(panel, Slab, Rail, 20, 2);
            if (!sourceVisible) NavigationBar(R(741, 82, 579, 43));
            else Text(R(741, 82, 579, 43), "GỐC MEME", 26, Ivory, Face.Smash);
            // Browsing another printed fragment must not switch the actual
            // selection or edit target outside the current filter.
            int displayed = sourceVisible ? sourceSelection : selected;
            var c = db.cards[displayed];
            var face = R(221, 65, 436, 436 * Ratio);
            if (sourceVisible || flipped)
            {
                Print(face, flipped ? -1 : displayed, sourceVisible);
                if (Hit(face, "Lật lá")) flipped = !flipped;
            }
            else if (prints.InspectFace(face,displayed,true)) flipped = true;
            bool customized = prints.Customized(displayed);
            bool pending = prints.Pending(displayed);
            string state = sourceVisible ? "Bản đi kèm" : prints.NeedsRepair(displayed) ? "Cần lưu lại" : customized ? (prints.IsPrivate(displayed) ? "Ảnh riêng" : "Đã căn") : pending ? "Chờ ảnh từ bạn" :
                prints.Expanded(displayed) ? "Ảnh đã mở rộng" : "Ảnh gốc";
            Text(R(205, 772, 177, 26), state + "  ·  " + c.original.code, 16,
                customized ? Mint : pending ? Sun : Sky, Face.Bold, TextAnchor.MiddleLeft, false, 12);
            Text(R(205, 797, 177, 41), sourceVisible || flipped ? Caption(c.Name, 14, 175) : "Kéo nghiêng · Bấm lật", 14, Ivory, Face.Bold, TextAnchor.MiddleLeft,false,11);
            if (!sourceVisible && Button(R(390, 778, 145, 46), "Gốc meme", null, true, 16))
            {
                ShowSource(true);
                return;
            }
            if (!sourceVisible) FrameButton(R(545, 778, 130, 46), openFraming);
            else
            {
                Box(R(707, 85, 2, 730), Rail);
                var evidence = db.Evidence(displayed);
                if (openSeal != null && evidence.SealPiece &&
                    Button(R(390, 778, 284, 46), "Xem sáu lá và clip X1", Sun, true, 17, true))
                {
                    openSeal();
                    return;
                }
                int piece = evidence.Draw(742, 144, 619, 597, db, prints, displayed);
                if (piece != displayed)
                {
                    sourceSelection = piece;
                    flipped = false;
                    return;
                }
                if (Button(R(742, 776, 620, 46), "Về chi tiết lá", Mint, true, 17)) ShowSource(false);
                CloseButton(panel);
                return;
            }
            Color accent = Tone(c);
            // Click the print to turn it over.
            Box(R(707, 85, 2, 730), Rail);
            Text(R(742, 140, 619, 104), c.Name, 36, Ivory, Face.Smash, TextAnchor.MiddleLeft, true, 22);
            Text(R(743, 248, 193, 38), TypeLabel(c), 20, accent, Face.Bold, TextAnchor.MiddleLeft, false, 14);            // These shortcuts jump from a card directly to compatible themes or similar roles.
            if (Trait(R(943, 247, 202, 39), "Chủ đề", c.theme, themes, true)) return;
            if (Trait(R(1157, 247, 205, 39), "Vai trò", c.role, roles, false)) return;
            Text(R(743, 290, 620, 36), CardStats(c), 19, Pale, Face.Bold, TextAnchor.MiddleLeft, false, 14);
            Text(R(743, 326, 619, 33), c.GroupNames, 17, Mint, Face.Bold, TextAnchor.MiddleLeft, false, 12);
            Box(R(742, 363, 619, 2), Rail);
            enlargedRules.Draw(displayed, c, CurrentReaderScale);
            Text(R(742, 728, 620, 36), (c.extra ? "Bộ phụ" : "Bộ chính") + "     /     Đang có " + counts[selected] +
                " trên " + c.original.limit + " bản cho phép", 16, Pale, Face.Bold);
            bool playable = examples != null && examples.Has(selected) && showExample != null;
            if (playable && Button(R(742, 776, 160, 46), "Xem trên sân", Sun, true, 16, true))
            {
                showExample(selected);
                return;
            }
            if (Button(playable ? R(911, 776, 145, 46) : R(742, 776, 193, 46), "Lá phối hợp", Sky, true, 16))
            {
                ResetFilters();
                affinity = selected;
                Escape();
                Filter();
                return;
            }
            PinButton(playable ? R(1065, 776, 111, 46) : R(948, 776, 177, 46));
            if (Button(playable ? R(1185, 776, 177, 46) : R(1138, 776, 224, 46), isEditor ? "Tiếp tục sửa" : "Về kho bài", Mint, true, 17)) Escape();
            CloseButton(panel);
        }

        bool Trait(Rect r, string label, string value, string[] options, bool byTheme)
        {
            bool hover = Hot(r);
            Border(r, hover ? Rail : Night, hover ? Mint : Rail, 8);
            Mid(R(r.x + 6, r.y, r.width - 30, r.height), label + " · " + value, 15, hover ? Mint : Pale, Face.Bold, 12);
            Chevron(new Vector2(r.xMax - 15, r.center.y), 1, hover ? Mint : Pale, 5);
            if (!Hit(r, "Lọc " + label + " " + value)) return false;
            int current = selected;
            int option = Array.IndexOf(options, value);
            ResetFilters();
            if (byTheme) theme = option; else role = option;
            Filter();
            Select(current, false);
            Escape();
            return true;
        }

        void Filters()
        {
            Rect panel = R(225, 76, 1150, 748);
            Border(panel, Slab, Rail, 20, 2);
            Text(R(265, 99, 650, 52), "BỘ LỌC", 32, Ivory, Face.Smash);
            ArtFilters(R(425, 102, 575, 44));
            Right(R(1010, 102, 270, 44), "Chọn một mục ở mỗi nhóm", 16, Pale, Face.Plain);
            float y = OptionsGrid(170, "Chủ đề", themes, ref theme, 5);
            y = OptionsGrid(y, "Vai trò trong bộ", roles, ref role, 5);
            OptionsGrid(y, "Loại lá", Types, ref type, 6);
            if (Button(R(265, 740, 197, 52), "Bỏ tất cả"))
            {
                ResetFilters();
                Filter();
            }
            Mid(R(475, 740, 543, 52), results.Count == 0 ? "Thử bỏ bớt điều kiện đang chọn" :
                "Kết hợp với ô tìm kiếm và thẻ đang mở", 16, Pale, Face.Plain, 12);
            if (Button(R(1040, 740, 294, 52), "Xem " + results.Count + " lá", Mint, true, 18, true)) Escape();
            CloseButton(panel);
        }

        float OptionsGrid(float y, string heading, string[] labels, ref int chosen, int cols)
        {
            Text(R(265, y, 860, 36), heading, 20, Ivory, Face.Bold);
            y += 46;
            float pitch = 1080f / cols;
            for (int i = 0; i < labels.Length; i++)
            {
                Rect cell = R(265 + i % cols * pitch, y + i / cols * 48, pitch - 10, 39);
                if (Tab(cell, labels[i], chosen == i))
                {
                    chosen = chosen == i ? 0 : i;
                    Filter();
                }
            }
            return y + ((labels.Length + cols - 1) / cols) * 48 + 26;
        }


        void Shelf()
        {
            Rect panel = R(143, 73, 1314, 754);
            Border(panel, Slab, Rail, 20, 2);
            Text(R(182, 92, 430, 53), "TỦ BỘ BÀI", 32, Ivory, Face.Smash);
            Right(R(683, 96, 684, 46), "Mở bộ để sửa hoặc chọn vào trận", 17, Pale, Face.Plain);
            if (Tab(R(183, 164, 246, 48), "Bộ mẫu   " + db.decks.Length, !onShelf))
            {
                onShelf = false;
                shelfPage = 0;
            }
            if (Tab(R(440, 164, 246, 48), "Đã lưu   " + slots.Count, onShelf))
            {
                onShelf = true;
                shelfPage = 0;
            }
            if (Button(R(1161, 164, 256, 47), "+   Tạo bộ trống", Sun))
            {
                RequestDeck(new Deck { id = NewId(), name = "Bộ của tôi", main = Array.Empty<string>(), extra = Array.Empty<string>() });
                return;
            }
            int total = onShelf ? slots.Count : db.decks.Length;
            int pages = Math.Max(1, (total + ShelfSize - 1) / ShelfSize);
            var list = R(183, 234, 1234, 483);
            shelfPage = Scroll(list, shelfPage, pages);
            if (total == 0)
            {
                Border(list, Night, Rail, 10);
                Mid(R(183, 411, 1234, 64), "Chưa lưu bộ nào", 27, Ivory);
                Mid(R(183, 477, 1234, 49), "Chọn bộ mẫu hoặc tạo bộ trống rồi lưu bản riêng vào đây.", 19, Pale, Face.Plain);
            }
            for (int k = 0; k < ShelfSize && shelfPage * ShelfSize + k < total; k++)
            {
                int i = shelfPage * ShelfSize + k;
                Deck deck = onShelf ? slots[i] : db.decks[i];
                if (ShelfCard(R(183 + k % 3 * 417, 234 + k / 3 * 166, 400, 149), deck)) return;
            }
            shelfPage = Page(R(686, 746, 228, 43), shelfPage, pages);
            CloseButton(panel);
        }

        bool ShelfCard(Rect r, Deck deck)
        {
            int id = deck.main.Length > 0 ? db.Id(deck.main[0]) : deck.extra.Length > 0 ? db.Id(deck.extra[0]) : -1;
            bool active = draft.id == deck.id;
            bool hover = Hot(r);
            string reason = onShelf ? ShelfIssue(deck) : null;
            string count = deck.main.Length + " chính   /   " + deck.extra.Length + " phụ";
            Border(r, hover ? Card : Night, active ? Mint : hover ? Sky : reason != null ? Sun : Rail, 12, active ? 2 : 1);
            var art = reason == null ? R(r.x + 15, r.y + 16, 117, 117) : R(r.x + 13, r.y + 10, 66, 66);
            if (id >= 0) Artwork(art, id);
            else Picture(Inset(art, 12), Tile("mark"));
            if (reason == null)
            {
                float left = r.x + 149;
                Text(R(left, r.y + 14, 231, 55), deck.name, 19, Ivory, Face.Bold, TextAnchor.UpperLeft, true, 12, true);
                Text(R(left, r.y + 70, 233, 26), count, 15, Pale, Face.Plain);
                Text(R(left, r.y + 103, 134, 32), active ? "Đang mở" : "Mở bộ", 16, Mint, Face.Bold);
            }
            else
            {
                Text(R(r.x + 92, r.y + 6, 294, 42), deck.name, 17, Ivory, Face.Bold, TextAnchor.MiddleLeft, true, 12, true);
                Text(R(r.x + 92, r.y + 49, 105, 25), deck.main.Length < 40 ? "Bản nháp" : "Cần sửa",
                    15, Sun, Face.Bold, TextAnchor.MiddleLeft, false, 11);
                Right(R(r.x + 201, r.y + 49, 184, 25), count, 14, Pale, Face.Plain, 11);
                Box(R(r.x + 14, r.y + 81, r.width - 28, 1), Rail);
                Text(R(r.x + 14, r.y + 85, 295, 58), reason, 15, Warning, Face.Plain, TextAnchor.MiddleLeft, true, 11);
            }
            if (onShelf && Button(R(r.xMax - 79, r.y + 99, 65, 35), "Xóa", null, !readOnly, 14))
            {
                DeleteSlot(deck);
                return true;
            }
            if (!onShelf) Chevron(new Vector2(r.xMax - 30, r.y + 120), 1, Pale);
            if (!Hit(r, "Mở bộ " + deck.name)) return false;
            RequestDeck(deck);
            return true;
        }

        void Confirm()
        {
            Rect panel = R(451, 294, 698, 312);
            Border(panel, Slab, Rail, 18, 2);
            Text(R(487, 323, 615, 51), confirmTitle, 29, Ivory, Face.Smash);
            Para(R(487, 393, 624, 100), confirmBody, 19, Pale, Face.Plain, 14);
            if (Button(R(487, 517, 260, 52), "Hủy")) Escape();
            if (Button(R(769, 517, 344, 52), confirmButton, Warning))
            {
                var action = confirmed;
                Escape();
                action?.Invoke();
            }
        }
    }
}
