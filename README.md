# Egg Order Puzzle (Unity, C#)

A small 2D logic game. Drag the eggs to find their hidden order. After every swap, the game tells you only how many eggs
are in the right place, not which ones.

I saw a similar mini-game in a mobile ad and built my own version to learn Unity.

**Unity 6 (2D, URP) · C#**



https://github.com/user-attachments/assets/da4b5dc0-45fd-4d1a-9610-157ec7f2ef4e



## Gameplay

- **One or two players.** With two players, a wrong swap passes the turn.
- **Normal mode:** a swap that lowers the number of correct eggs resets the round.
- **Hard mode:** every swap must improve the result.
- **Growing difficulty:** another egg is added every three rounds.

## What to look at

| Area | File |
|---|---|
| Rounds, swaps and scoring | [`GameManager.cs`](Assets/Scripts/GameManager.cs) |
| Dragging an egg | [`Egg.cs`](Assets/Scripts/Egg.cs) |
| Menu choices carried between scenes | [`GameSession.cs`](Assets/Scripts/GameSession.cs) |
| Music that follows the game | [`MusicPlayer.cs`](Assets/Scripts/MusicPlayer.cs) |

## Running it

1. Open the folder in Unity 6 (version 6000.4.11f1).
2. Choose **Window > TextMeshPro > Import TMP Essential Resources**.
3. Open `Assets/Scenes/Menu.unity` and press Play.

I built this project with Claude as an AI coding assistant. The art and sound were generated with its help.
