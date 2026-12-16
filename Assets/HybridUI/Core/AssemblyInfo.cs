using System.Runtime.CompilerServices;

// Lets the EditMode tests drive internal lifecycle types (UIInstance, UITransitionTable) before the facade exists.
[assembly: InternalsVisibleTo("Assembly-CSharp-Editor")]
