# Balance simulation (Python 3, no extra packages)

A Python copy of the battle rules in `Assets/Scripts/Battle/Battle.cs`, used to balance M4.
Both teams pick skills at random and aim at the lowest-HP target (the AI v1 rule).

- `python winrates.py` - win rate of each monster in random same-level 3v3 battles (aim for ~50%).
- `python ladder.py` - simulated full arena climbs: battles needed to beat the champion,
  attempts per floor, team level at the end.

Edit `data.py` to try changes, then copy the values into the tables at the top of
`Assets/Editor/GameDataBuilder.cs` and run Tools > Reset Game Data To Defaults in Unity.
If the battle rules in Battle.cs change, update `engine.py` to match.
