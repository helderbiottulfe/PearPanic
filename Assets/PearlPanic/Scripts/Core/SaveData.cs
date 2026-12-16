using UnityEngine;

namespace PearlPanic
{
    /// <summary>Best score, kept between sessions with PlayerPrefs.</summary>
    public static class SaveData
    {
        const string BestKey = "PearlPanic_BestScore";

        public static int BestScore => PlayerPrefs.GetInt(BestKey, 0);

        /// <summary>Stores the score if it beats the best. Returns true for a new best.</summary>
        public static bool SubmitScore(int score)
        {
            if (score <= BestScore) return false;
            PlayerPrefs.SetInt(BestKey, score);
            PlayerPrefs.Save();
            return true;
        }
    }
}
