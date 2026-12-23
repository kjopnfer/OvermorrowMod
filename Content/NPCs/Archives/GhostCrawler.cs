using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Content.Tiles.Archives;
using ReLogic.Utilities;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.NPCs.Archives
{
    public class GhostCrawler : ModNPC
    {
        public override string Texture => AssetDirectory.ArchiveNPCs + "DeerSpine";

        private const int SpineFrames = 11;
        public const int TailSheetFrames = 8;
        private const int TailFrames = 5;
        private const int HandFrames = 4;

        private static readonly int[] VertebraCenterY = { 68, 70, 72, 72, 74, 76, 78, 76, 70, 64, 60 };
        public static readonly Vector2 TailSocket = new(65, 40);
        private static readonly Vector2 BicepShoulder = new(100, 85);
        private static readonly Vector2 BicepElbow = new(462, 86);
        private static readonly Vector2 ArmElbow = new(16, 22);
        private static readonly Vector2 ArmWrist = new(258, 22);
        private static readonly Vector2 HandWrist = new(39, 112);

        private static readonly float UpperArmLength = Vector2.Distance(BicepShoulder, BicepElbow);
        private static readonly float ForearmLength = Vector2.Distance(ArmElbow, ArmWrist);
        private const float BodyHalfWidth = 85f;
        private const float ShoulderBack = 70f;
        private const float ReachDistance = 420f;
        private const float DragEndDistance = 160f;
        private const float ReachSpread = 40f;
        private const float PushForward = 220f;
        private const float PushSpread = 240f;
        private const float MinStride = 90f;
        private const float StraightPullDuration = 100f;
        private const float TurnPullDuration = 45f;
        private const float MaxStepTurn = 0.5f;
        private const float MaxReachAngle = 1.05f;
        private const float TurnRange = MathHelper.PiOver2;
        private const float StopTurnDistance = 60f;

        private Vector2 forward = Vector2.UnitX;
        private readonly Vector2[] handWorld = new Vector2[2];
        private readonly Vector2[] plantWorld = new Vector2[2];
        private int activeArm;
        private float pullProgress;
        private float pullDuration = StraightPullDuration;
        private float pullStride;
        private Vector2 stepDir = Vector2.UnitX;
        private float stepStartAngle;
        private float stepTurn;
        private Vector2 pullStartCenter;
        private bool gaitInitialized;

        private Limb[] limbs;

        private static readonly SoundStyle AmbienceSound = new($"{nameof(OvermorrowMod)}/Sounds/GhostAmbience") { IsLooped = true, Volume = 0.5f };
        private static readonly SoundStyle WhisperSound = new($"{nameof(OvermorrowMod)}/Sounds/GhostWhisper") { Volume = 0.9f };

        private SlotId ambienceSlot;
        private bool foundPlayer;

        private const int TailSegments = 10;
        private const int SegmentCount = SpineFrames - 1 + TailSegments;
        private const float SpineSpacing = 33f;
        private const float PelvisSpacing = 30f;
        private const float TailSpacing = 44f;
        private readonly Vector2[] segmentPos = new Vector2[SegmentCount];

        public int HeadWhoAmI { get; set; } = -1;

        private GhostHead Head => HeadWhoAmI >= 0 && Main.npc[HeadWhoAmI].active && Main.npc[HeadWhoAmI].ModNPC is GhostHead head ? head : null;

        public Vector2 Forward => forward;

        private class Limb
        {
            public float ForwardOffset;
            public float SideOffset;
            public float Side;
            public float Upper;
            public float Fore;
            public float Thickness;
            public float Reach;
            public float ReachAngle;
            public float Period;
            public float Phase;
            public float PrevPhase;
            public Vector2 HandWorld;
            public Vector2 PlantWorld;
        }

        public override void SetStaticDefaults()
        {
            Main.npcFrameCount[Type] = SpineFrames;
        }

        public override void SetDefaults()
        {
            NPC.width = 220;
            NPC.height = 180;
            NPC.lifeMax = 1000;
            NPC.damage = 25;
            NPC.defense = 0;
            NPC.knockBackResist = 0f;
            NPC.dontTakeDamage = true;
            NPC.friendly = false;
            NPC.noGravity = true;
            NPC.noTileCollide = true;
            NPC.aiStyle = -1;
            NPC.HitSound = SoundID.NPCHit1;
        }

        public override bool CheckActive() => false;

        public override void OnSpawn(IEntitySource source)
        {
            if (Main.netMode != NetmodeID.MultiplayerClient)
                HeadWhoAmI = NPC.NewNPC(NPC.GetSource_FromAI(), (int)NPC.Center.X, (int)NPC.Center.Y, ModContent.NPCType<GhostHead>(), 0, NPC.whoAmI);
        }

        public override void OnKill()
        {
            if (Head is GhostHead head)
                head.NPC.active = false;
        }

        public override void AI()
        {
            NPC.TargetClosest(true);
            Player target = Main.player[NPC.target];
            NPC.velocity = Vector2.Zero;

            ArchiveLights.Disturb(NPC.Center);

            if (Main.dedServ) return;

            if (!gaitInitialized)
                InitGait();

            Vector2 toPlayer = target.Center - NPC.Center;
            if (toPlayer.Length() > 2400f)
            {
                TeleportNear(target, 1100f);
                toPlayer = target.Center - NPC.Center;
            }

            UpdateSounds(toPlayer.Length());
            UpdateGait(toPlayer);

            NPC.direction = NPC.spriteDirection = forward.X >= 0f ? 1 : -1;
        }

        public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
        {
            if (gaitInitialized)
                DrawSegments(spriteBatch);

            if (gaitInitialized)
                foreach (Limb limb in limbs)
                    DrawLimb(spriteBatch, limb);

            DrawBody(spriteBatch);

            if (gaitInitialized)
                for (int i = 0; i < 2; i++)
                    DrawArm(spriteBatch, i);

            Head?.DrawNeckAndHead(spriteBatch);
            return false;
        }

        private void UpdateSounds(float distanceToPlayer)
        {
            if (!SoundEngine.TryGetActiveSound(ambienceSlot, out _))
                ambienceSlot = SoundEngine.PlaySound(AmbienceSound, NPC.Center, FollowGhost);

            float findDistance = 600f;
            float loseDistance = 1600f;
            if (distanceToPlayer > loseDistance)
                foundPlayer = false;
            else if (!foundPlayer && distanceToPlayer < findDistance)
            {
                foundPlayer = true;
                SoundEngine.PlaySound(WhisperSound, NPC.Center);
            }
        }

        private bool FollowGhost(ActiveSound sound)
        {
            if (!NPC.active || NPC.type != Type) return false;

            sound.Position = NPC.Center;
            return true;
        }

        private void TeleportNear(Player target, float distance)
        {
            foundPlayer = false;

            Vector2 side = (NPC.Center - target.Center).SafeNormalize(-forward);
            Vector2 shift = target.Center + side * distance - NPC.Center;

            NPC.Center += shift;
            pullStartCenter += shift;
            for (int i = 0; i < 2; i++)
            {
                handWorld[i] += shift;
                plantWorld[i] += shift;
            }

            foreach (Limb limb in limbs)
            {
                limb.HandWorld += shift;
                limb.PlantWorld += shift;
            }

            for (int i = 0; i < SegmentCount; i++)
                segmentPos[i] += shift;

            if (Head is GhostHead head)
                head.NPC.Center += shift;
        }

        private static Vector2 Perp(Vector2 v) => new Vector2(-v.Y, v.X);
        private static float Side(int armIndex) => armIndex == 0 ? 1f : -1f;
        private Vector2 Shoulder(int armIndex) => NPC.Center - forward * ShoulderBack + Perp(forward) * (Side(armIndex) * BodyHalfWidth);

        private void InitGait()
        {
            for (int i = 0; i < 2; i++)
                handWorld[i] = plantWorld[i] = Shoulder(i) + forward * ReachDistance;
            activeArm = 0;
            StartPull(forward);

            CreateLimbs();
            CreateSegments();
            gaitInitialized = true;
        }

        private void CreateSegments()
        {
            Vector2 pos = NPC.Center;
            for (int i = 0; i < SegmentCount; i++)
            {
                pos -= forward * SegmentSpacing(i);
                segmentPos[i] = pos;
            }
        }

        private static bool IsSpineSegment(int i) => i < SpineFrames - 1;
        private static float SegmentSpacing(int i)
        {
            if (IsSpineSegment(i))
                return SpineSpacing;

            return i == SpineFrames - 1 ? PelvisSpacing : TailSpacing;
        }
        private static int TailFrame(int tailIndex) => tailIndex == TailSegments - 1 ? 0 : Math.Max(TailFrames - 1 - tailIndex, 1);

        private void CreateLimbs()
        {
            Vector2 perp = Perp(forward);
            float fwdAngle = forward.ToRotation();

            int count = 6;
            limbs = new Limb[count];

            float[] sides = new float[count];
            sides[0] = sides[1] = 1f;
            sides[2] = sides[3] = -1f;
            for (int r = 4; r < count; r++)
                sides[r] = Main.rand.NextBool() ? 1f : -1f;
            for (int r = count - 1; r > 0; r--)
            {
                int j = Main.rand.Next(r + 1);
                (sides[r], sides[j]) = (sides[j], sides[r]);
            }

            for (int i = 0; i < count; i++)
            {
                float side = sides[i];
                var limb = new Limb
                {
                    Side = side,
                    SideOffset = side * BodyHalfWidth * Main.rand.NextFloat(0.45f, 1f),
                    ForwardOffset = Main.rand.NextFloat(-180f, 0f),
                    Upper = Main.rand.NextFloat(90f, 200f),
                    Fore = Main.rand.NextFloat(90f, 200f),
                    ReachAngle = side * Main.rand.NextFloat(0.15f, 0.7f),
                    Period = Main.rand.NextFloat(70f, 140f),
                    Phase = Main.rand.NextFloat(),
                };
                limb.Reach = (limb.Upper + limb.Fore) * Main.rand.NextFloat(0.78f, 0.9f);
                limb.PrevPhase = limb.Phase;
                limb.Thickness = limb.Upper / UpperArmLength;

                Vector2 socket = NPC.Center + forward * limb.ForwardOffset + perp * limb.SideOffset;
                Vector2 reachDir = (fwdAngle + limb.ReachAngle).ToRotationVector2();
                limb.HandWorld = limb.PlantWorld = socket + reachDir * limb.Reach;
                limbs[i] = limb;
            }
        }

        private void StartPull(Vector2 aim)
        {
            float fwdAngle = forward.ToRotation();
            float angleToAim = MathHelper.WrapAngle(aim.ToRotation() - fwdAngle);
            float turnFactor = MathHelper.Clamp(Math.Abs(angleToAim) / TurnRange, 0f, 1f);

            stepTurn = MathHelper.Clamp(angleToAim, -MaxStepTurn, MaxStepTurn);
            stepStartAngle = fwdAngle;
            stepDir = (fwdAngle + stepTurn).ToRotationVector2();

            pullDuration = MathHelper.Lerp(StraightPullDuration, TurnPullDuration, turnFactor);
            pullStride = MathHelper.Lerp(ReachDistance - DragEndDistance, MinStride, turnFactor);
            pullStartCenter = NPC.Center;
            pullProgress = 0f;

            plantWorld[activeArm] = handWorld[activeArm];
        }

        private void UpdateGait(Vector2 toPlayer)
        {
            Vector2 aim = forward;
            if (toPlayer.Length() > StopTurnDistance)
                aim = toPlayer.SafeNormalize(forward);

            pullProgress += 1f / pullDuration;
            if (pullProgress >= 1f)
            {
                ApplyPull(1f);
                activeArm = 1 - activeArm;
                StartPull(aim);
            }

            float linear = MathHelper.Clamp(pullProgress, 0f, 1f);
            ApplyPull(MathHelper.SmoothStep(0f, 1f, linear));

            float angleToAim = MathHelper.WrapAngle(aim.ToRotation() - forward.ToRotation());
            float turnFactor = MathHelper.Clamp(Math.Abs(angleToAim) / TurnRange, 0f, 1f);
            float turnSide = angleToAim >= 0f ? 1f : -1f;
            float reachLean = MathHelper.Clamp(angleToAim, -MaxReachAngle, MaxReachAngle);
            Vector2 reachDir = (forward.ToRotation() + reachLean).ToRotationVector2();

            UpdateReachArm(linear, reachDir, turnFactor, turnSide);
            UpdateLimbs();
            UpdateSegments();
        }

        private void UpdateSegments()
        {
            Vector2 ahead = NPC.Center;
            for (int i = 0; i < SegmentCount; i++)
            {
                Vector2 dir = (ahead - segmentPos[i]).SafeNormalize(forward);
                segmentPos[i] = ahead - dir * SegmentSpacing(i);
                ahead = segmentPos[i];
            }
        }

        private void UpdateLimbs()
        {
            Vector2 perp = Perp(forward);
            float fwdAngle = forward.ToRotation();

            foreach (Limb limb in limbs)
            {
                limb.Phase = Frac(limb.Phase + 1f / limb.Period);

                Vector2 socket = NPC.Center + forward * limb.ForwardOffset + perp * limb.SideOffset;
                Vector2 reachDir = (fwdAngle + limb.ReachAngle).ToRotationVector2();

                bool inPull = limb.Phase >= 0.5f;
                bool wasPull = limb.PrevPhase >= 0.5f;

                if (inPull && !wasPull)
                    limb.PlantWorld = limb.HandWorld;

                if (inPull)
                {
                    limb.HandWorld = limb.PlantWorld;
                }
                else
                {
                    float t = MathHelper.SmoothStep(0f, 1f, limb.Phase / 0.5f);
                    Vector2 target = socket + reachDir * limb.Reach;
                    limb.HandWorld = Vector2.Lerp(limb.PlantWorld, target, t);
                }

                limb.PrevPhase = limb.Phase;
            }
        }

        private void ApplyPull(float t)
        {
            forward = (stepStartAngle + stepTurn * t).ToRotationVector2();
            NPC.Center = pullStartCenter + stepDir * (pullStride * t);
            handWorld[activeArm] = plantWorld[activeArm];
        }

        private void UpdateReachArm(float linear, Vector2 reachDir, float turnFactor, float turnSide)
        {
            int reaching = 1 - activeArm;
            Vector2 target = ArmTarget(reaching, Shoulder(reaching), Perp(forward), reachDir, turnFactor, turnSide);
            handWorld[reaching] = Vector2.Lerp(plantWorld[reaching], target, MathHelper.SmoothStep(0f, 1f, linear));
        }

        private Vector2 ArmTarget(int armIndex, Vector2 shoulder, Vector2 perp, Vector2 reachDir, float turnFactor, float turnSide)
        {
            Vector2 ahead = shoulder + reachDir * ReachDistance + perp * (Side(armIndex) * ReachSpread);
            if (Side(armIndex) == turnSide)
                return ahead;

            Vector2 push = shoulder + forward * PushForward + perp * (Side(armIndex) * PushSpread);
            return Vector2.Lerp(ahead, push, turnFactor);
        }

        private void DrawArm(SpriteBatch spriteBatch, int armIndex)
        {
            int handFrame = HandFrame(armIndex == activeArm, pullProgress);
            DrawArmBones(spriteBatch, Shoulder(armIndex), handWorld[armIndex], Side(armIndex), UpperArmLength, ForearmLength, 1f, handFrame, Color.White);
        }

        private void DrawLimb(SpriteBatch spriteBatch, Limb limb)
        {
            Vector2 perp = Perp(forward);
            Vector2 socket = NPC.Center + forward * limb.ForwardOffset + perp * limb.SideOffset;
            bool planted = limb.Phase >= 0.5f;
            int handFrame = HandFrame(planted, planted ? (limb.Phase - 0.5f) * 2f : limb.Phase * 2f);

            DrawArmBones(spriteBatch, socket, limb.HandWorld, limb.Side, limb.Upper, limb.Fore, limb.Thickness, handFrame, new Color(150, 150, 170));
        }

        private static int HandFrame(bool planted, float progress)
        {
            int curl = (int)MathHelper.Clamp(progress * 8f, 0f, HandFrames - 1);
            return planted ? curl : HandFrames - 1 - curl;
        }

        private static void DrawArmBones(SpriteBatch spriteBatch, Vector2 shoulder, Vector2 target, float side, float upper, float fore, float thickness, int handFrame, Color tint)
        {
            SolveArm(shoulder, target, side, upper, fore, out Vector2 elbow, out Vector2 hand);

            bool flipped = side > 0f;
            DrawBone(spriteBatch, Sprite("DeerBicep"), BicepShoulder, BicepElbow, shoulder, elbow, thickness, flipped, tint);
            DrawBone(spriteBatch, Sprite("DeerArm"), ArmElbow, ArmWrist, elbow, hand, thickness, flipped, tint);

            Texture2D handTexture = Sprite("DeerHand");
            Rectangle frame = handTexture.Frame(1, HandFrames, 0, handFrame);
            bool mirrored = side < 0f;
            Vector2 origin = new(mirrored ? frame.Width - HandWrist.X : HandWrist.X, HandWrist.Y);
            float rotation = (hand - elbow).ToRotation() + MathHelper.PiOver2;
            Color color = Lighting.GetColor(hand.ToTileCoordinates()).MultiplyRGB(tint);
            spriteBatch.Draw(handTexture, hand - Main.screenPosition, frame, color, rotation, origin, thickness, mirrored ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0f);
        }

        private static void DrawBone(SpriteBatch spriteBatch, Texture2D texture, Vector2 spriteStart, Vector2 spriteEnd, Vector2 start, Vector2 end, float thickness, bool flipped, Color tint)
        {
            if (flipped)
            {
                spriteStart.Y = texture.Height - spriteStart.Y;
                spriteEnd.Y = texture.Height - spriteEnd.Y;
            }

            Vector2 bone = spriteEnd - spriteStart;
            float length = Vector2.Distance(start, end);
            float stretch = MathF.Sqrt(Math.Max(length * length - bone.Y * bone.Y * thickness * thickness, 1f)) / Math.Abs(bone.X);
            float rotation = (end - start).ToRotation() - new Vector2(bone.X * stretch, bone.Y * thickness).ToRotation();
            Color color = Lighting.GetColor(start.ToTileCoordinates()).MultiplyRGB(tint);
            spriteBatch.Draw(texture, start - Main.screenPosition, null, color, rotation, spriteStart, new Vector2(stretch, thickness), flipped ? SpriteEffects.FlipVertically : SpriteEffects.None, 0f);
        }

        private static Texture2D Sprite(string name) => ModContent.Request<Texture2D>(AssetDirectory.ArchiveNPCs + name).Value;

        private static void SolveArm(Vector2 shoulder, Vector2 target, float side, float upper, float fore, out Vector2 elbow, out Vector2 hand)
        {
            Vector2 toTarget = target - shoulder;
            float distance = MathHelper.Clamp(toTarget.Length(), Math.Abs(upper - fore) + 1f, upper + fore - 1f);
            float dirAngle = toTarget.ToRotation();

            float cosShoulder = (upper * upper + distance * distance - fore * fore) / (2f * upper * distance);
            float shoulderAngle = (float)Math.Acos(MathHelper.Clamp(cosShoulder, -1f, 1f));

            float upperAngle = dirAngle + shoulderAngle * side;
            elbow = shoulder + upperAngle.ToRotationVector2() * upper;

            float foreAngle = (target - elbow).ToRotation();
            hand = elbow + foreAngle.ToRotationVector2() * fore;
        }

        private void DrawBody(SpriteBatch spriteBatch)
        {
            Texture2D spine = TextureAssets.Npc[NPC.type].Value;
            DrawSpineFrame(spriteBatch, spine, SpineFrames - 1, NPC.Center, forward);
        }

        private void DrawSegments(SpriteBatch spriteBatch)
        {
            Texture2D spine = TextureAssets.Npc[NPC.type].Value;
            Texture2D tail = Sprite("DeerTail");

            for (int i = SegmentCount - 1; i >= 0; i--)
            {
                Vector2 ahead = i == 0 ? NPC.Center : segmentPos[i - 1];
                Vector2 dir = (ahead - segmentPos[i]).SafeNormalize(forward);

                if (IsSpineSegment(i))
                    DrawSpineFrame(spriteBatch, spine, SpineFrames - 2 - i, segmentPos[i], dir);
                else
                    DrawVertebra(spriteBatch, tail, tail.Frame(1, TailSheetFrames, 0, TailFrame(i - (SpineFrames - 1))), TailSocket, segmentPos[i], dir);
            }
        }

        private static void DrawSpineFrame(SpriteBatch spriteBatch, Texture2D spine, int frame, Vector2 position, Vector2 facing)
        {
            DrawVertebra(spriteBatch, spine, spine.Frame(1, SpineFrames, 0, frame), new Vector2(spine.Width / 2, VertebraCenterY[frame]), position, facing);
        }

        private static void DrawVertebra(SpriteBatch spriteBatch, Texture2D texture, Rectangle frame, Vector2 socket, Vector2 position, Vector2 facing)
        {
            spriteBatch.Draw(texture, position - Main.screenPosition, frame, Lighting.GetColor(position.ToTileCoordinates()), facing.ToRotation() - MathHelper.PiOver2, socket, 1f, SpriteEffects.None, 0f);
        }

        private static float Frac(float value) => value - (float)Math.Floor(value);
    }
}
