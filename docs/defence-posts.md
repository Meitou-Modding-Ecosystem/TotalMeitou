# Defence posts

Players save where their defenders stand, and the turrets they man, then send them all back to those posts with one order when a raid or
a siege comes. A clean-room take on the idea of the RE_Kenshi plugin Kenshi Defensive Positions (Workshop 3771736126): nothing of its code,
text or name is used.

## Using it

- **Save posts**: each selected character's post becomes where it stands now, and the turret it mans now, if any. Saving again moves it.
- **To posts**: each selected character with a post turns its jobs off (the orders panel's Jobs toggle, so it doesn't wander off to work
  mid fight) and mans its turret again. If the turret can't be manned (gone, unbuilt or someone else at it) it walks to where it stood
  instead. Characters without a post are left alone.
- **Forget**: the selected characters' posts are dropped.
- The Meitou HUD has the three as buttons above the Command Dock (utility pills), hidden by the setting Defence posts buttons. The same
  three orders are key actions on the settings' Controls page (Save defence posts, Man defence posts, Forget defence posts), unbound until the player binds them,
  and they work with the Faithful interface too.
- All three work while the game is paused.

## Rules

- Only the player's own living characters get posts; in multiplayer a player orders only their own (the server checks it).
- Posts are kept per character by its lasting id, saved with the game (`DefencePosts`, `IModSaveData`) and added to the state hash. After
  a load the posts of characters the game no longer keeps are dropped.
- Turning jobs back on is the player's: the orders panel's Jobs toggle.

## Code

`TotalMeitou/Posts/`: `DefencePosts` (the system), `PostsCommand` (the order, for the seat's selection when it names nobody), `PostsCodec`
(the command across machines), `PostControls` (key actions and the HUD buttons). Tests: `TotalMeitou.Tests/DefencePostsTests.cs`.
