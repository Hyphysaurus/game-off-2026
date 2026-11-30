using System;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Local Paddle Rally simulation. Coordinates use court-height units, with +Y up.</summary>
    internal sealed class FamilyComputerMatch
    {
        internal enum Contact { Paddle, Wall }
        internal event Action<Contact> Bounced;

        internal const float Width = 1.66f;
        internal const float BallRadius = 0.018f;
        internal const float PaddleWidth = 0.027f;
        internal const float LeftX = 0.10f;
        internal const float RightX = Width - LeftX;
        private const float MaxStep = 1f / 120f;
        private const float MaxFrameTime = 0.05f;
        private const float MaxDeflection = 0.95f;
        private const float PaddleEnglish = 0.16f;
        private const float RivalReaction = 0.18f;
        private const float RivalLead = 0.12f;
        private const float RivalError = 0.09f;

        private readonly FamilyComputerSettings settings;
        private Vector2 velocity;
        private float rivalAim;
        private float rivalThink;

        internal FamilyComputerMatch(FamilyComputerSettings settings) => this.settings = settings;

        internal Vector2 Ball { get; private set; }
        internal float Player { get; private set; }
        internal float Rival { get; private set; }
        internal int PlayerScore { get; private set; }
        internal int RivalScore { get; private set; }
        internal float ServeTime { get; private set; }
        internal int Target => Mathf.Clamp(settings.pointsToWin, 1, 15);
        internal float PaddleHeight => Mathf.Clamp(settings.paddleHeight, 0.15f, 0.4f);
        internal bool Finished => PlayerScore >= Target || RivalScore >= Target;

        internal void Reset()
        {
            PlayerScore = RivalScore = 0;
            Serve(-1f);
        }

        private void Serve(float direction)
        {
            int pointsPlayed = PlayerScore + RivalScore;
            float slope = (pointsPlayed % 2 == 0 ? 1f : -1f) * (0.30f + (pointsPlayed % 3) * 0.09f);
            Player = Rival = rivalAim = 0.5f;
            rivalThink = RivalReaction;
            Ball = new Vector2(Width * 0.5f, 0.5f);
            velocity = new Vector2(direction, slope).normalized * Mathf.Clamp(settings.serveSpeed, 0.2f, 2f);
            ServeTime = Mathf.Clamp(settings.serveDelay, 0.1f, 2f);
        }

        internal void Tick(float dt, float paddleInput)
        {
            float remaining = Mathf.Min(dt, MaxFrameTime);
            while (remaining > 0f && !Finished)
            {
                float step = Mathf.Min(remaining, MaxStep);
                Step(step, paddleInput);
                remaining -= step;
            }
        }

        private void Step(float dt, float input)
        {
            float halfPaddle = PaddleHeight * 0.5f;
            float oldPlayer = Player;
            float oldRival = Rival;
            Player = Mathf.Clamp(Player + input * Mathf.Clamp(settings.paddleSpeed, 0.5f, 3f) * dt, halfPaddle, 1f - halfPaddle);
            if (ServeTime > 0f)
            {
                ServeTime = Mathf.Max(0f, ServeTime - dt);
                return;
            }

            rivalThink -= dt;
            if (rivalThink <= 0f)
            {
                rivalThink = RivalReaction;
                float error = Mathf.Sin((Ball.x + PlayerScore * 2f + RivalScore) * 7f) * RivalError;
                rivalAim = velocity.x > 0f && Ball.x > Width * 0.43f ? Ball.y + velocity.y * RivalLead + error : 0.5f;
            }
            Rival = Mathf.Clamp(Mathf.MoveTowards(Rival, rivalAim, Mathf.Clamp(settings.rivalSpeed, 0.1f, 2f) * dt), halfPaddle, 1f - halfPaddle);

            Vector2 start = Ball;
            Vector2 end = start + velocity * dt;
            float contact = PaddleWidth * 0.5f + BallRadius;
            float face = velocity.x < 0f ? LeftX + contact : RightX - contact;
            bool left = velocity.x < 0f;
            bool crosses = left ? start.x >= face && end.x < face : start.x <= face && end.x > face;
            if (crosses)
            {
                float fraction = (face - start.x) / (end.x - start.x);
                float impactY = ReflectY(Mathf.Lerp(start.y, end.y, fraction), out bool wallBeforePaddle);
                float paddle = left ? Mathf.Lerp(oldPlayer, Player, fraction) : Mathf.Lerp(oldRival, Rival, fraction);
                if (Mathf.Abs(impactY - paddle) <= halfPaddle + BallRadius)
                {
                    float paddleMovement = left ? Player - oldPlayer : Rival - oldRival;
                    float angle = Mathf.Clamp((impactY - paddle) / halfPaddle + Mathf.Sign(paddleMovement) *
                        Mathf.Clamp01(Mathf.Abs(paddleMovement) / dt) * PaddleEnglish, -1f, 1f) * MaxDeflection;
                    float speedCap = Mathf.Max(Mathf.Clamp(settings.serveSpeed, 0.2f, 2f), Mathf.Clamp(settings.maxBallSpeed, 0.3f, 3f));
                    float speed = Mathf.Min(speedCap, velocity.magnitude * (1f + Mathf.Clamp(settings.speedGainPerHit, 0f, 0.3f)));
                    velocity = new Vector2((left ? 1f : -1f) * Mathf.Cos(angle), Mathf.Sin(angle)) * speed;
                    end = new Vector2(face, impactY) + velocity * (dt * (1f - fraction));
                    // A corner return can include a wall reflection before the paddle face.
                    if (wallBeforePaddle) Bounced?.Invoke(Contact.Wall);
                    Bounced?.Invoke(Contact.Paddle);
                }
            }

            end.y = ReflectY(end.y, out bool wallHit);
            if (wallHit)
            {
                velocity.y = -velocity.y;
                Bounced?.Invoke(Contact.Wall);
            }
            Ball = end;
            if (end.x < -BallRadius)
            {
                RivalScore++;
                if (!Finished) Serve(-1f);
            }
            else if (end.x > Width + BallRadius)
            {
                PlayerScore++;
                if (!Finished) Serve(1f);
            }
        }

        private static float ReflectY(float y, out bool hit)
        {
            hit = y < BallRadius || y > 1f - BallRadius;
            if (y < BallRadius) return 2f * BallRadius - y;
            if (y > 1f - BallRadius) return 2f * (1f - BallRadius) - y;
            return y;
        }
    }
}
