using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;

namespace MessiProject.Game.Features
{
    public enum QuestIntentType { Kill, Collect, Talk, Reach, PK }

    public class QuestIntention
    {
        public QuestIntentType Type;
        public int TargetId;
        public int RequiredCount;
    }

    public class QuestData
    {
        public int MissionId;
        public string Name;
        public string Description;
        public int LevelMin;
        public int LevelMax;
        public int Prequest;
        public List<int> BeginNpcIds = new List<int>();
        public List<int> FinishNpcIds = new List<int>();
        public string Prize;
        public List<QuestIntention> Intentions = new List<QuestIntention>();
    }

    public class PlayerQuestState
    {
        public int PlayerId;
        public int MissionId;
        public bool IsActive;
        public bool IsCompleted;
        public int[] ProgressPerIntention;
    }

    public static class QuestSystem
    {
        public static Dictionary<int, QuestData> Quests = new Dictionary<int, QuestData>();
        private static Dictionary<int, Dictionary<int, PlayerQuestState>> PlayerStates = new Dictionary<int, Dictionary<int, PlayerQuestState>>();

        #region Load / Parse

        public static void Load()
        {
            string filePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "TaskType.txt");
            if (!File.Exists(filePath))
            {
                filePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "QuestInfo.ini");
                if (!File.Exists(filePath))
                {
                    Console.WriteLine("[QuestSystem] TaskType.txt or QuestInfo.ini NOT FOUND!!!");
                    return;
                }
            }

            string[] lines = File.ReadAllLines(filePath);
            QuestData quest = null;

            foreach (var rawLine in lines)
            {
                var line = rawLine.Trim();
                if (string.IsNullOrWhiteSpace(line)) continue;

                // بداية بلوك: [1] أو [Quest] أو أي سطر يبدأ بـ [
                if (line.StartsWith("[") && line.EndsWith("]"))
                {
                    if (quest != null && quest.MissionId > 0 && !Quests.ContainsKey(quest.MissionId))
                        Quests.Add(quest.MissionId, quest);

                    quest = new QuestData();
                    continue;
                }

                if (quest == null) continue;

                var parts = line.Split(new char[] { '=' }, 2);
                if (parts.Length < 2) continue;

                string key = parts[0].Trim();
                string value = parts[1].Trim();

                switch (key)
                {
                    case "MissionId":
                    case "MissionID":
                        int missionId;
                        if (int.TryParse(value, out missionId))
                            quest.MissionId = missionId;
                        break;

                    case "Name":
                    case "TaskName":
                        quest.Name = value;
                        break;

                    case "Content":
                        quest.Description = value;
                        break;

                    case "Lv_min":
                    case "LvMin":
                        int lvMin;
                        if (int.TryParse(value, out lvMin))
                            quest.LevelMin = lvMin;
                        break;

                    case "Lv_max":
                    case "LvMax":
                        int lvMax;
                        if (int.TryParse(value, out lvMax))
                            quest.LevelMax = lvMax;
                        break;

                    case "Prequest":
                        int preQuest;
                        if (int.TryParse(value, out preQuest))
                            quest.Prequest = preQuest;
                        break;

                    case "Prize":
                        quest.Prize = value;
                        ParsePrize(value, quest);
                        break;

                    case "BeginNpcId":
                    case "BeginNpc":
                        quest.BeginNpcIds = ParseNpcList(value);
                        break;

                    case "FinishNpcId":
                    case "FinishNpc":
                        quest.FinishNpcIds = ParseNpcList(value);
                        break;

                    default:
                        if (key.StartsWith("Intention", StringComparison.OrdinalIgnoreCase))
                        {
                            if (key.Equals("IntentionDesp", StringComparison.OrdinalIgnoreCase))
                            {
                                quest.Description = string.Format("{0} {1}", quest.Description ?? "", value);
                            }
                            else if (key.Equals("IntentAmount", StringComparison.OrdinalIgnoreCase))
                            {
                                // يمكن استخدامه لاحقاً
                            }
                            else
                            {
                                try
                                {
                                    var intents = ParseIntentionsFromLine(value);
                                    if (intents != null && intents.Count > 0)
                                    {
                                        foreach (var it in intents)
                                            quest.Intentions.Add(it);
                                    }
                                }
                                catch (Exception ex)
                                {
                                    Console.WriteLine(string.Format("[QuestSystem] Warning: failed to parse intention '{0}' for mission {1}: {2}", value, quest.MissionId, ex.Message));
                                }
                            }
                        }
                        break;
                }
            }

            if (quest != null && quest.MissionId > 0 && !Quests.ContainsKey(quest.MissionId))
                Quests.Add(quest.MissionId, quest);

            Console.WriteLine(string.Format("[QuestSystem] Loaded {0} quests successfully!", Quests.Count));
        }

        private static void ParsePrize(string rawPrize, QuestData quest)
        {
            // دالة مبسطة: نخزن النص كما هو في quest.Prize (تمت بالفعل).
            // إذا أردت استخراج Exp/Money/Items فعليًا، أضف منطق التحليل هنا.
        }

        private static List<int> ParseNpcList(string raw)
        {
            var result = new List<int>();
            if (string.IsNullOrWhiteSpace(raw)) return result;

            var parts = raw.Split(new char[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries);

            foreach (var part in parts)
            {
                var p = part.Trim();
                int id;

                // لو هو رقم مباشر
                if (int.TryParse(p, out id))
                {
                    if (id > 0) result.Add(id);
                    continue;
                }

                // ابحث عن أرقام داخل النص باستخدام Regex (آمن بدون LINQ)
                var matches = Regex.Matches(p, @"\d+");
                if (matches != null && matches.Count > 0)
                {
                    var firstMatch = matches[0];
                    if (firstMatch != null)
                    {
                        if (int.TryParse(firstMatch.Value, out id) && id > 0)
                        {
                            result.Add(id);
                            continue;
                        }
                    }
                }

                // لو لم نجد أرقام، يمكنك إضافة lookup باسم الـ NPC إلى ID هنا إذا كانت لديك قاعدة بيانات أسماء
                // مثال: if (NpcDatabase.TryGetIdByName(p, out id)) result.Add(id);
            }

            // إزالة التكرارات
            var distinct = new List<int>();
            foreach (var r in result)
            {
                if (!distinct.Contains(r)) distinct.Add(r);
            }
            return distinct;
        }

        private static List<QuestIntention> ParseIntentionsFromLine(string value)
        {
            var list = new List<QuestIntention>();
            if (string.IsNullOrWhiteSpace(value)) return list;

            string line = value.Trim();

            // 1) استخراج كل أقواس [...] المتسلسلة (مثل [item_t ...][chk_item ...])
            var bracketMatches = Regex.Matches(line, @"

\[[^\]

]+\]

");
            if (bracketMatches != null && bracketMatches.Count > 0)
            {
                var blocks = new List<string>();
                foreach (Match m in bracketMatches) blocks.Add(m.Value.Trim('[', ']'));

                for (int i = 0; i < blocks.Count; i++)
                {
                    var b = blocks[i];
                    var lower = b.ToLower();

                    if (lower.StartsWith("item_t") || lower.StartsWith("item"))
                    {
                        int itemId = 0;
                        var parts = b.Split(new char[] { ' ', ',' }, StringSplitOptions.RemoveEmptyEntries);
                        for (int p = 1; p < parts.Length; p++)
                        {
                            int tmp;
                            if (int.TryParse(parts[p], out tmp)) { itemId = tmp; break; }
                        }

                        for (int j = i + 1; j < blocks.Count; j++)
                        {
                            var nb = blocks[j];
                            var chk = Regex.Match(nb, @"chk_item\s+(\d+)\s*,\s*(\d+)", RegexOptions.IgnoreCase);
                            if (chk.Success)
                            {
                                int chkItemId = 0, chkCount = 1;
                                int.TryParse(chk.Groups[1].Value, out chkItemId);
                                int.TryParse(chk.Groups[2].Value, out chkCount);
                                var intent = new QuestIntention { Type = QuestIntentType.Collect, TargetId = chkItemId > 0 ? chkItemId : itemId, RequiredCount = chkCount };
                                list.Add(intent);
                                break;
                            }
                        }
                        continue;
                    }

                    if (lower.StartsWith("mob") || lower.StartsWith("monster"))
                    {
                        int mobId = 0;
                        var parts = b.Split(new char[] { ' ', ',' }, StringSplitOptions.RemoveEmptyEntries);
                        for (int p = 1; p < parts.Length; p++)
                        {
                            int tmp;
                            if (int.TryParse(parts[p], out tmp)) { mobId = tmp; break; }
                        }

                        for (int j = i + 1; j < blocks.Count; j++)
                        {
                            var nb = blocks[j];
                            var chkq = Regex.Match(nb, @"chk_quest\s+(\d+)\s*,\s*\d+\s*,\s*\d+\s*,\s*(\d+)", RegexOptions.IgnoreCase);
                            if (chkq.Success)
                            {
                                int questId = 0, count = 1;
                                int.TryParse(chkq.Groups[1].Value, out questId);
                                int.TryParse(chkq.Groups[2].Value, out count);
                                var intent = new QuestIntention { Type = QuestIntentType.Kill, TargetId = mobId > 0 ? mobId : questId, RequiredCount = count };
                                list.Add(intent);
                                break;
                            }
                        }
                        continue;
                    }

                    var chkItemOnly = Regex.Match(b, @"chk_item\s+(\d+)\s*,\s*(\d+)", RegexOptions.IgnoreCase);
                    if (chkItemOnly.Success)
                    {
                        int id = 0, cnt = 1;
                        int.TryParse(chkItemOnly.Groups[1].Value, out id);
                        int.TryParse(chkItemOnly.Groups[2].Value, out cnt);
                        list.Add(new QuestIntention { Type = QuestIntentType.Collect, TargetId = id, RequiredCount = cnt });
                        continue;
                    }

                    var chkQuestOnly = Regex.Match(b, @"chk_quest\s+(\d+)\s*,\s*\d+\s*,\s*\d+\s*,\s*(\d+)", RegexOptions.IgnoreCase);
                    if (chkQuestOnly.Success)
                    {
                        int questId = 0, cnt = 1;
                        int.TryParse(chkQuestOnly.Groups[1].Value, out questId);
                        int.TryParse(chkQuestOnly.Groups[2].Value, out cnt);
                        list.Add(new QuestIntention { Type = QuestIntentType.Kill, TargetId = questId, RequiredCount = cnt });
                        continue;
                    }
                }
            }

            // 2) إذا لم نجد أقواس أو بعد استخراج الأقواس، حاول تحليل النص الحر
            var numMatch = Regex.Match(line, @"\b(\d+)\b");
            if (numMatch.Success && list.Count == 0)
            {
                int num; int.TryParse(numMatch.Groups[1].Value, out num);
                if (Regex.IsMatch(line, @"\b(kill|slay|defeat)\b", RegexOptions.IgnoreCase))
                    list.Add(new QuestIntention { Type = QuestIntentType.Kill, TargetId = num, RequiredCount = 1 });
                else if (Regex.IsMatch(line, @"\b(pick|collect|gather|get)\b", RegexOptions.IgnoreCase))
                    list.Add(new QuestIntention { Type = QuestIntentType.Collect, TargetId = num, RequiredCount = 1 });
                else
                    list.Add(new QuestIntention { Type = QuestIntentType.Talk, TargetId = num, RequiredCount = 1 });
            }

            // 3) تحليل أوامر نصية بسيطة بدون أرقام
            if (list.Count == 0)
            {
                if (Regex.IsMatch(line, @"\b(talk to|speak with|pay a visit|visit)\b", RegexOptions.IgnoreCase))
                {
                    var m = Regex.Match(line, @"\b(\d{3,6})\b");
                    int id = 0; if (m.Success) int.TryParse(m.Groups[1].Value, out id);
                    list.Add(new QuestIntention { Type = QuestIntentType.Talk, TargetId = id, RequiredCount = 1 });
                }
                else if (Regex.IsMatch(line, @"\b(light|ignite|light up|light the)\b", RegexOptions.IgnoreCase))
                {
                    list.Add(new QuestIntention { Type = QuestIntentType.Reach, TargetId = 0, RequiredCount = 1 });
                }
                else if (Regex.IsMatch(line, @"\b(kill|slay|defeat)\b", RegexOptions.IgnoreCase))
                {
                    list.Add(new QuestIntention { Type = QuestIntentType.Kill, TargetId = 0, RequiredCount = 1 });
                }
                else
                {
                    Console.WriteLine(string.Format("[QuestSystem] Warning: Unknown intention format (fallback) -> {0}", value));
                    list.Add(new QuestIntention { Type = QuestIntentType.Talk, TargetId = 0, RequiredCount = 1 });
                }
            }

            return list;
        }

        #endregion

        #region State Management

        private static PlayerQuestState GetOrCreateState(int playerId, QuestData quest)
        {
            if (!PlayerStates.ContainsKey(playerId))
                PlayerStates[playerId] = new Dictionary<int, PlayerQuestState>();

            var map = PlayerStates[playerId];
            if (!map.ContainsKey(quest.MissionId))
            {
                map[quest.MissionId] = new PlayerQuestState
                {
                    PlayerId = playerId,
                    MissionId = quest.MissionId,
                    IsActive = false,
                    IsCompleted = false,
                    ProgressPerIntention = new int[quest.Intentions.Count]
                };
            }
            return map[quest.MissionId];
        }

        public static PlayerQuestState GetState(int playerId, int missionId)
        {
            if (!Quests.ContainsKey(missionId)) return null;
            var quest = Quests[missionId];
            return GetOrCreateState(playerId, quest);
        }

        #endregion

        #region Quest Actions

        public static void StartQuest(int playerId, int missionId)
        {
            if (!Quests.ContainsKey(missionId)) return;
            var quest = Quests[missionId];
            var state = GetOrCreateState(playerId, quest);

            if (state.IsActive || state.IsCompleted) return;
            state.IsActive = true;
            state.IsCompleted = false;
            state.ProgressPerIntention = new int[quest.Intentions.Count];

            Console.WriteLine(string.Format("[Quest] Player {0} started quest {1}", playerId, quest.Name));
        }

        public static void CompleteQuest(int playerId, int missionId)
        {
            if (!Quests.ContainsKey(missionId)) return;
            var quest = Quests[missionId];
            var state = GetOrCreateState(playerId, quest);

            if (!state.IsActive) return;
            state.IsActive = false;
            state.IsCompleted = true;

            Console.WriteLine(string.Format("[Quest] Player {0} completed quest {1}", playerId, quest.Name));
            Console.WriteLine(string.Format("[Reward] Prize: {0}", quest.Prize ?? "none"));

            // هنا يمكنك إضافة منطق منح الجوائز للاعب (Exp, Items, Money) حسب بنية مشروعك
        }

        public static void UpdateProgress(int playerId, int missionId, int intentionIndex, int amount)
        {
            if (!Quests.ContainsKey(missionId)) return;
            var quest = Quests[missionId];
            var state = GetOrCreateState(playerId, quest);

            if (!state.IsActive || state.IsCompleted) return;
            if (intentionIndex < 0 || intentionIndex >= state.ProgressPerIntention.Length) return;

            state.ProgressPerIntention[intentionIndex] += amount;
            if (state.ProgressPerIntention[intentionIndex] > quest.Intentions[intentionIndex].RequiredCount)
                state.ProgressPerIntention[intentionIndex] = quest.Intentions[intentionIndex].RequiredCount;

            Console.WriteLine(string.Format("[Quest] Player {0} progress {1}: {2}/{3}",
                playerId,
                quest.Name,
                state.ProgressPerIntention[intentionIndex],
                quest.Intentions[intentionIndex].RequiredCount));

            bool allDone = true;
            for (int i = 0; i < quest.Intentions.Count; i++)
            {
                if (state.ProgressPerIntention[i] < quest.Intentions[i].RequiredCount)
                {
                    allDone = false;
                    break;
                }
            }
            if (allDone) CompleteQuest(playerId, missionId);
        }

        #endregion
    }
}
