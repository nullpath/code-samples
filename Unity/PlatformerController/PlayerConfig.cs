using UnityEngine;

namespace Player.Controller
{
    [CreateAssetMenu(menuName = "Game/Player/Config")]
    internal class PlayerConfig : ScriptableObject
    {
        [Header("Data")]
        [SerializeField] internal float MovementSpeed = 30;

        [Header("Jump")]
        [SerializeField] internal int JumpCount = 1;
        [SerializeField] internal float JumpHeight = 3f;
        [SerializeField] internal float JumpTimeToApex = 0.3f;
        [SerializeField] internal float JumpFall = 1f;
        [SerializeField] internal float JumpCutFall = 1.25f;
        [Range(0, 1)] [SerializeField] internal float JumpMinCutPercent = 0f;
        [Range(0, 1)] [SerializeField] internal float JumpMaxCutPercent = 0.8f;
        [SerializeField] internal float JumpCoyoteTime = 0.05f;
        [SerializeField] internal float JumpInputBuffer = 0.2f;
        [Tooltip("Vertical speed below which the player is treated as falling (instead of checking exactly <= 0)")]
        [SerializeField] internal float VelocityFallThreshold = 0.5f;

        [Header("Ground Check")]
        [Tooltip("Maximum surface slope (in degrees) still treated as ground. Steeper surfaces count as walls or ceilings.")]
        [SerializeField] internal float MaxGroundAngle = 45f;

        internal float GravityStrength => -(2 * JumpHeight) / (JumpTimeToApex * JumpTimeToApex);
        internal float GravityScale => GravityStrength / Physics.gravity.y;
        internal float GravityJumpFall => GravityScale * JumpFall;
        internal float GravityJumpCutFall => GravityScale * JumpCutFall;

        internal float JumpForce => Mathf.Sqrt(2 * JumpHeight * Mathf.Abs(GravityStrength));
        internal float GroundNormalMinY => Mathf.Cos(MaxGroundAngle * Mathf.Deg2Rad);
    }
}