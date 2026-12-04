using UnityEngine;

namespace Game
{
    public interface IVisibilityQuery
    {
        bool IsVisibleTo(int team, Vector3 worldPos);
    }

    public class AlwaysVisible : IVisibilityQuery
    {
        public bool IsVisibleTo(int team, Vector3 worldPos) => true;
    }

    /// <summary>Global sight rule. Plan 3 replaces this with the fog of war.</summary>
    public static class Visibility
    {
        public static IVisibilityQuery Current = new AlwaysVisible();
    }
}
