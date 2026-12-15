# `Scripts/People`

The mod's street characters and the scenes they play: the pool of twelve every scene shares, uniforms and kit, poses, the ambulance crew's way and its stretcher.

## Read first

- `ActorPool.cs`: the twelve characters every scene shares.
- `ActorRole.cs`: one person's part in a scene.
- `StreetActor.cs`: one character: walk, stand, pose.
- `CrewWay.cs`: the ambulance crew's one way out and back.

## What People gates

The people option is for the characters at scenes: drivers, paramedics and officers at an accident (`AccidentCast`), the officer at a traffic stop (`RoadsideStop`), fire, street and custody scenes, and the staff at stations.
The street police (`PolicePresence`, `BeatPatrol`) are gated by Police, Police on the streets and How often officers patrol alone (`PatrolOptionRules`), never by People.

## Documentation

How it works, its rules and its tests: [Street scenes](../../../../../docs/features/street-scenes.md).
How the code is laid out, and how features meet: [Architecture](../../../../../docs/reference/architecture.md).

Maintained by the Real Life Overhaul maintainer.
