using UnityEngine;

namespace Player.Controller
{
    internal class PlayerModel
    {
        // static data
        readonly PlayerConfig _config;
        
        // runtime data
        internal Vector2 MovementDirection;
        internal bool IsJumping;
        internal bool IsJumpCut;

        internal bool IsGrounded;

        internal int JumpsLeft;
        internal float CoyoteTimer;
        internal float JumpBufferTimer;
        internal float JumpElapsedTime;

        internal bool CanJump => JumpsLeft > 0 || CoyoteTimer > 0f;
        internal bool HasBufferedJump => JumpBufferTimer > 0f;

        internal PlayerModel(PlayerConfig config)
        {
            _config = config;
            JumpsLeft = config.JumpCount;
        }

        internal void Tick(float deltaTime)
        {
            if (!IsGrounded)
            {
                bool coyoteExpired = CoyoteTimer > 0f && CoyoteTimer <= deltaTime;
                CoyoteTimer = Mathf.Max(0f, CoyoteTimer - deltaTime);

                if (coyoteExpired && !IsJumping)
                    JumpsLeft--;
            }

            if (JumpBufferTimer > 0f)
                JumpBufferTimer = Mathf.Max(0f, JumpBufferTimer - deltaTime);

            if (IsJumping)
                JumpElapsedTime += deltaTime;
        }
        
        internal Vector3 CalculateMovementVelocity()
        {
            return new Vector3(MovementDirection.x, 0, MovementDirection.y).normalized  * _config.MovementSpeed;
        }

        internal Vector3 CalculateJumpVelocity()
        {
            return Vector3.up * _config.JumpForce;
        }
        
        internal float GetGravityScale(float verticalVelocity)
        {
            if (verticalVelocity > _config.VelocityFallThreshold)
                return IsJumpCut ? _config.GravityJumpCutFall : _config.GravityScale;

            return _config.GravityJumpFall;
        }

        internal void BufferJump()
        {
            JumpBufferTimer = _config.JumpInputBuffer;
        }

        internal void ConsumeJump()
        {
            JumpsLeft--;
            CoyoteTimer = 0f;
            JumpBufferTimer = 0f;
            JumpElapsedTime = 0f;
            IsJumping = true;
            IsJumpCut = false;
        }
        
        internal void TryCutJump()
        {
            if (!IsJumping) return;

            float apexPercent = JumpElapsedTime / _config.JumpTimeToApex;
            if (apexPercent >= _config.JumpMinCutPercent && apexPercent <= _config.JumpMaxCutPercent)
                IsJumpCut = true;
        }

        internal void Land()
        {
            JumpsLeft = _config.JumpCount;
            CoyoteTimer = _config.JumpCoyoteTime;
            IsJumping = false;
            IsJumpCut = false;
        }
    }
}