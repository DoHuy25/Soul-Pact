using System.Runtime.CompilerServices;

// The EditMode tests may use the internal setters and lists of the meta game to set up a situation
// (a chosen dungeon node, a relic already owned, a given amount of gold...). Game code outside
// Game.Meta can only read them.
[assembly: InternalsVisibleTo("Game.Battle.Tests")]
