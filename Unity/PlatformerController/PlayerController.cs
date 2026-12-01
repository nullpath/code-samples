using UnityEngine;

namespace Player.Controller
{
    internal class PlayerController
    {
        readonly PlayerView _view;
        readonly PlayerModel _model;

        internal PlayerController(PlayerModel model, PlayerView view)
        {
            _model = model;
            _view = view;
        }

        internal void Update()
        {
            _model.Tick(Time.deltaTime);

            if (_model.HasBufferedJump && _model.CanJump)
                PerformJump();
        }

        internal void FixedUpdate()
        {
            Vector3 targetMovement = _model.CalculateMovementVelocity();
            
            _view.Move(targetMovement);
            _view.ApplyGravity(_model.GetGravityScale(_view.VerticalVelocity));
        }

        internal void Jump()
        {
            if (_model.CanJump)
                PerformJump();
            else
                _model.BufferJump();
        }

        internal void ReleaseJump()
        {
            _model.TryCutJump();
        }

        void PerformJump()
        {
            Vector3 targetVelocity = _model.CalculateJumpVelocity();
            _view.Jump(targetVelocity);

            _model.ConsumeJump();
        }
    }
}
