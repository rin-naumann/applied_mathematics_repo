using TMPro;
using UnityEngine;

// Only job: show the values it's given. It knows nothing about the player or the world.
public class GameUI : MonoBehaviour
{
    public TMP_Text livesText;
    public TMP_Text timerText;
    public TMP_Text messageText;
    public TMP_Text statusText;

    public void Refresh(float elapsedTime, int health, bool hasWon, bool hasLost, string status)
    {
        int minutes = (int)(elapsedTime / 60f);
        float seconds = elapsedTime % 60f;

        timerText.text = $"Timer: {minutes:00}:{seconds:00.0}";
        livesText.text = $"Lives: {health}";

        if (statusText != null) statusText.text = status;

        if (messageText != null) messageText.text = hasWon ? "YOU WIN!\nPress R to restart" : hasLost ? "GAME OVER\nPress R to restart" : "";
    }
}