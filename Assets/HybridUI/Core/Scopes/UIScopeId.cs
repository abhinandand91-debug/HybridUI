using System;
using UnityEngine.SceneManagement;

namespace HybridUI.Core
{
    // Names the scope that owns a UI (ADR-0007): the root scope, or the scope of one loaded scene, which closes
    // when that scene unloads. Instance scopes are reached through UIContext.UI, not by id.
    public readonly struct UIScopeId : IEquatable<UIScopeId>
    {
        public static readonly UIScopeId Root = new UIScopeId(UIScopeKind.Root, 0);

        private UIScopeId(UIScopeKind kind, int value)
        {
            Kind = kind;
            Value = value;
        }

        public UIScopeKind Kind { get; }

        // Scene handle for scene scopes, instance id for instance scopes, 0 for root.
        public int Value { get; }

        public static UIScopeId ForScene(Scene scene)
        {
            if (!scene.IsValid())
            {
                throw new ArgumentException("A scene scope needs a valid, loaded scene.", nameof(scene));
            }

            return ForSceneHandle(scene.handle);
        }

        internal static UIScopeId ForSceneHandle(int sceneHandle)
        {
            return new UIScopeId(UIScopeKind.Scene, sceneHandle);
        }

        internal static UIScopeId ForInstance(UIInstanceId instance)
        {
            return new UIScopeId(UIScopeKind.Instance, instance.Value);
        }

        public bool Equals(UIScopeId other)
        {
            return Kind == other.Kind && Value == other.Value;
        }

        public override bool Equals(object obj)
        {
            return obj is UIScopeId other && Equals(other);
        }

        public override int GetHashCode()
        {
            return ((int)Kind * 397) ^ Value;
        }

        public override string ToString()
        {
            return Kind + " " + Value;
        }

        public static bool operator ==(UIScopeId left, UIScopeId right)
        {
            return left.Equals(right);
        }

        public static bool operator !=(UIScopeId left, UIScopeId right)
        {
            return !left.Equals(right);
        }
    }
}
