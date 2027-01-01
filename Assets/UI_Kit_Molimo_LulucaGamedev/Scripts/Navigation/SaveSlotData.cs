using System;
using System.Collections.Generic;

namespace MolimoByLulucaGameDev
{
    [Serializable]
    public class SaveSlotData
    {
        public int slotId = 1;
        public bool isOccupied = false;
        public string playerName = string.Empty;
        public string currentLevelSceneName = "GameplayHUD";
        public string currentLevelDisplayName = "Santuário Interior";
        public float playtimeSeconds = 0f;
        public string lastSavedIso = string.Empty;
        public int progressPercent = 0;
        public int aurumBalance = 1450;

        public string FormattedPlaytime
        {
            get
            {
                int totalSec = (int)Math.Max(0, playtimeSeconds);
                int h = totalSec / 3600;
                int m = (totalSec % 3600) / 60;
                int s = totalSec % 60;
                return $"{h:00}:{m:00}:{s:00}";
            }
        }

        public string FormattedDate
        {
            get
            {
                if (string.IsNullOrWhiteSpace(lastSavedIso)) return "—";
                if (DateTime.TryParse(lastSavedIso, out DateTime parsed))
                {
                    return parsed.ToLocalTime().ToString("yyyy-MM-dd HH:mm");
                }
                return lastSavedIso;
            }
        }
    }

    [Serializable]
    public class SaveSlotCollection
    {
        public int activeSlotId = 0;
        public List<SaveSlotData> slots = new List<SaveSlotData>();
    }
}
