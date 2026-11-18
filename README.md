# Save File Description
The save system serializes the `GameData` object into JSON to then be written to a file locally on disk. The `GameData` object saves the following fields:
- `version`: A version identifier (specifically checked to equal 1) to ensure the save file format matches the current code.
- `lastActiveScene`: The name or identifier of the last active scene the player was in.
- `playerPosition`: The 3D world coordinates (x, y, z) of the player's position.
- `playerRotation`: The rotation (x, y, z, w) of the player.
- `completedLevels`: A list of strings representing the levels or stages the player has successfully completed.
