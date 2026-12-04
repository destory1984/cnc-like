using UnityEngine;
using UnityEngine.InputSystem;

namespace Game
{
    /// <summary>Fixed-angle quarter-view camera: pans and zooms, never rotates.</summary>
    [RequireComponent(typeof(Camera))]
    public class RtsCameraController : MonoBehaviour
    {
        public const float Pitch = 55f;
        public const float Yaw = 45f;

        public Rect mapBounds = new Rect(0, 0, 200, 200);
        public float minHeight = 12f;
        public float maxHeight = 45f;
        public float panSpeed = 30f;
        public float zoomStep = 4f;
        public float edgeBorderPx = 8f;

        public Vector3 Focus { get; private set; }
        public float Height { get; private set; } = 30f;

        Vector3 shakeOffset;

        void Start()
        {
            Focus = CameraMath.ClampFocus(GroundPointUnderCamera(), mapBounds);
            Apply();
        }

        public void JumpTo(Vector3 groundPoint)
        {
            Focus = CameraMath.ClampFocus(groundPoint, mapBounds);
            Apply();
        }

        /// <summary>Set each frame by CameraShake; zero when not shaking.</summary>
        public void SetShakeOffset(Vector3 offset) => shakeOffset = offset;

        void Update()
        {
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            Vector2 dir = Vector2.zero;
            if (kb != null)
            {
                if (kb.wKey.isPressed) dir.y += 1;
                if (kb.sKey.isPressed) dir.y -= 1;
                if (kb.dKey.isPressed) dir.x += 1;
                if (kb.aKey.isPressed) dir.x -= 1;
            }
            if (mouse != null && Application.isFocused)
            {
                dir += CameraMath.EdgeScrollDir(mouse.position.ReadValue(),
                    new Vector2(Screen.width, Screen.height), edgeBorderPx);
                float scroll = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(scroll) > 0.01f)
                    Height = CameraMath.ClampHeight(Height - Mathf.Sign(scroll) * zoomStep, minHeight, maxHeight);
            }
            dir = Vector2.ClampMagnitude(dir, 1f);

            // Screen axes mapped onto the ground through the fixed yaw.
            var yawRot = Quaternion.Euler(0f, Yaw, 0f);
            Vector3 right = yawRot * Vector3.right;
            Vector3 forward = yawRot * Vector3.forward;
            float speed = panSpeed * (Height / 30f);
            Focus = CameraMath.ClampFocus(Focus + (right * dir.x + forward * dir.y) * speed * Time.unscaledDeltaTime, mapBounds);
            Apply();
        }

        void Apply()
        {
            var rot = Quaternion.Euler(Pitch, Yaw, 0f);
            float dist = Height / Mathf.Sin(Pitch * Mathf.Deg2Rad);
            transform.SetPositionAndRotation(Focus - rot * Vector3.forward * dist + shakeOffset, rot);
        }

        Vector3 GroundPointUnderCamera()
        {
            var ray = new Ray(transform.position, transform.forward);
            var plane = new Plane(Vector3.up, Vector3.zero);
            return plane.Raycast(ray, out float t) ? ray.GetPoint(t) : new Vector3(transform.position.x, 0, transform.position.z);
        }
    }
}
