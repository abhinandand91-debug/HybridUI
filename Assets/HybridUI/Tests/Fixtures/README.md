# Test fixtures

Test-only types that must live in Assembly-CSharp rather than the test assembly (Assembly-CSharp-Editor). Every file is wrapped in `#if UNITY_EDITOR` so nothing here ships in a player build.
