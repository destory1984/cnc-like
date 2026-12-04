using UnityEngine;

namespace Game
{
    public interface IMover
    {
        void MoveTo(Vector3 dest);
        void Stop();
        bool IsMoving { get; }
        float StoppingRadius { get; }
    }
}
