using UnityEngine;

namespace Honk
{
    /// <summary>
    /// 도망치는 거위. 장애물에는 절대 걸리지 않는다: 건초더미는 폴짝 뛰어넘고, 수레는 푸드덕대며 날아 넘는다.
    /// 가끔 깃털 뭉치를 떨어뜨린다.
    /// Z 위치는 GameManager가 추격 거리에 맞춰 정해 주고, 이 스크립트는 속도와 레인, 연출만 담당한다.
    /// </summary>
    public class GooseAI : MonoBehaviour
    {
        public HonkConfig config;
        public GameManager game;
        public TrackSpawner track;
        public Transform visual;
        [Tooltip("투망에 걸렸을 때 켜지는 오브젝트")]
        public GameObject netVisual;
        [Tooltip("확성기에 맞거나 부딪혀 멈칫할 때 머리 위에서 도는 오브젝트")]
        public Transform stunVisual;

        public int Lane { get; private set; } = HonkLanes.Center;
        public float CurrentSpeed { get; private set; }
        /// <summary>가속 배율. GameManager가 가속 중에만 1보다 크게 둔다 (기본 속도에만 곱함).</summary>
        public float BoostMultiplier { get; set; } = 1f;
        public bool IsSlowed => Time.time < slowUntil;
        public bool IsStunned => Time.time < stunUntil;
        public bool IsEating => Time.time < eatUntil;
        /// <summary>장애물을 뛰어넘고 잠깐 빨라진 상태</summary>
        public bool IsHopBoosting => Time.time < hopBoostUntil;

        readonly AnimatorLink anim = new AnimatorLink();
        HonkArtSet art;

        float slowUntil;
        float stunUntil;
        float eatUntil;
        float lureUntil;
        float hopBoostUntil;

        // 전력 질주와 도주 (honk-prototype 브랜치 방식)
        float sprintCharge;
        float sprintEnd;
        float lastHitElapsed;
        float nextDodge;
        /// <summary>전력 질주 중 (게이지가 다 차면 잠깐 아주 빠르게)</summary>
        public bool IsSprinting => game && game.IsRunning && game.Elapsed < sprintEnd;
        /// <summary>머리 위 게이지. 차오르다가 1이 되면 질주하고, 질주하는 동안 다시 비워진다.</summary>
        public float SprintGauge => IsSprinting ? Mathf.Clamp01((sprintEnd - game.Elapsed) / Mathf.Max(0.01f, config.sprintDuration)) : sprintCharge;
        /// <summary>아이템에 한동안 안 맞아 도주 속도로 달리는 중</summary>
        public bool BreakingAway => game && game.Elapsed - lastHitElapsed >= config.breakawayDelay &&
            !IsSlowed && !IsStunned && !IsEating && Time.time >= lureUntil;
        bool Cornered => game.farmer && game.Distance <= config.dodgeDistance;
        float speedRamp = 1f; // 0 = 멈춤, 1 = 제 속도. 아이템에 맞으면 0이 되고 gooseAccelTime 동안 다시 오른다
        float nextLaneChange;
        float nextDrop;
        float xVelocity;
        float hopT = -1f;
        float hopHeight;
        float hopDuration = 0.5f;
        bool flying;
        float surgePhase;
        Transform wingL;
        Transform wingR;

        // 넣은 3D 모델의 날개 뼈 (팔 뼈). 날 때 코드로 퍼덕인다
        Transform modelRoot;
        Transform wingBoneL;
        Transform wingBoneR;
        Quaternion wingSetL, wingBaseL, wingSetR, wingBaseR;

        /// <summary>수레를 날아 넘는 중(날개를 퍼덕임)</summary>
        public bool IsFlying => flying && hopT >= 0f;

        /// <summary>넣은 모델에 Animator가 있으면 연결한다.</summary>
        public void BindAnimator(HonkArtSet artSet)
        {
            art = artSet;
            anim.Bind(transform);
            FindWingBones();
        }

        /// <summary>넣은 모델에서 날개(팔) 뼈를 찾는다. 이름이 LeftArm / RightArm으로 끝나는 뼈 (Mixamo: mixamorig:LeftArm).</summary>
        void FindWingBones()
        {
            modelRoot = HonkArt.FindCustom(transform);
            wingBoneL = wingBoneR = null;
            if (!modelRoot) return;
            foreach (var t in modelRoot.GetComponentsInChildren<Transform>(true))
            {
                if (t.name.EndsWith("LeftArm")) wingBoneL = t;
                else if (t.name.EndsWith("RightArm")) wingBoneR = t;
            }
            if (wingBoneL) wingSetL = wingBaseL = wingBoneL.localRotation;
            if (wingBoneR) wingSetR = wingBaseR = wingBoneR.localRotation;
        }

        // 애니메이터가 뼈를 움직인 뒤에 날개만 덧붙여 퍼덕인다
        void LateUpdate()
        {
            if (!modelRoot || (!wingBoneL && !wingBoneR)) return;
            float lift = IsFlying ? 12f + 24f * Mathf.Sin(Time.time * config.gooseFlapSpeed) : 0f;
            FlapBone(wingBoneL, lift, ref wingSetL, ref wingBaseL);
            FlapBone(wingBoneR, lift, ref wingSetR, ref wingBaseR);
        }

        /// <summary>날개 뼈를 모델의 앞쪽 축을 중심으로 돌려 위아래로 든다 (뼈의 로컬 축 방향과 상관없이 동작).</summary>
        void FlapBone(Transform bone, float lift, ref Quaternion lastSet, ref Quaternion lastBase)
        {
            if (!bone) return;
            // 애니메이터가 이번 프레임에 이 뼈를 다시 쓰지 않았다면, 지난번에 더한 회전을 먼저 되돌린다 (회전이 쌓이지 않게)
            if (bone.localRotation == lastSet) bone.localRotation = lastBase;
            lastBase = bone.localRotation;
            if (lift != 0f)
            {
                float side = modelRoot.InverseTransformPoint(bone.position).x >= 0f ? 1f : -1f;
                bone.rotation = Quaternion.AngleAxis(side * lift, modelRoot.forward) * bone.rotation;
            }
            lastSet = bone.localRotation;
        }

        public void ResetGoose()
        {
            Lane = HonkLanes.Center;
            slowUntil = stunUntil = eatUntil = lureUntil = hopBoostUntil = 0f;
            sprintCharge = sprintEnd = lastHitElapsed = nextDodge = 0f;
            hopT = -1f;
            flying = false;
            xVelocity = 0f;
            FindWings();
            CurrentSpeed = 0f;
            speedRamp = 1f;
            nextLaneChange = Time.time + config.gooseLaneChangeInterval;
            nextDrop = Time.time + config.gooseDropInterval;
            surgePhase = Random.Range(0f, Mathf.PI * 2f);

            Vector3 p = transform.position;
            p.x = HonkLanes.X(Lane, config.laneWidth);
            p.y = 0f;
            transform.position = p;
            UpdateVisuals(0f);
        }

        /// <summary>놓쳤을 때 연출용: 농부와 같은 레인으로 바로 옮기고 걸려 있던 상태를 푼다.</summary>
        public void BeginEscape(int lane)
        {
            Lane = Mathf.Clamp(lane, 0, HonkLanes.Count - 1);
            slowUntil = stunUntil = eatUntil = lureUntil = hopBoostUntil = 0f;
            sprintCharge = sprintEnd = lastHitElapsed = nextDodge = 0f;
            hopT = -1f;
            flying = false;
            xVelocity = 0f;
            Vector3 p = transform.position;
            p.x = HonkLanes.X(Lane, config.laneWidth);
            p.y = 0f;
            transform.position = p;
        }

        void InterruptSprint()
        {
            lastHitElapsed = game ? game.Elapsed : 0f;
            sprintEnd = 0f;
            sprintCharge = 0f;
        }

        // 방해를 받는 동안에는 차지 않는다. 아이템을 맞히면 처음부터 다시 찬다.
        void ChargeSprint(float dt)
        {
            if (config.sprintChance <= 0f || !game.IsRunning || IsSprinting || IsStunned || IsSlowed || IsEating ||
                Time.time < lureUntil || (game.items && game.items.Locked)) return;
            sprintCharge += dt / Mathf.Max(0.1f, config.sprintInterval);
            if (sprintCharge < 1f) return;
            sprintCharge = 0f;
            if (Random.value <= config.sprintChance)
            {
                sprintEnd = game.Elapsed + config.sprintDuration;
                game.Cue(new HudCue(CueType.GooseBoost));
            }
        }

        public void SetZ(float z)
        {
            Vector3 p = transform.position;
            p.z = z;
            transform.position = p;
        }

        public void ApplyNet()
        {
            InterruptSprint();
            slowUntil = Time.time + config.netDuration;
            speedRamp = 0f; // 맞는 순간 멈췄다가 처음부터 다시 가속
        }

        public void ApplyMegaphone()
        {
            InterruptSprint();
            stunUntil = Mathf.Max(stunUntil, Time.time + config.megaphoneStunTime);
        }

        /// <summary>옥수수 쪽으로 한 레인만 당겨 오고, 잠깐 멈춰 먹는다.</summary>
        public void ApplyCorn(int cornLane)
        {
            int step = cornLane > Lane ? 1 : cornLane < Lane ? -1 : 0;
            Lane = Mathf.Clamp(Lane + step, 0, HonkLanes.Count - 1);
            lureUntil = Time.time + config.cornLureTime;
            eatUntil = Time.time + config.laneChangeTime + config.cornEatTime;
            InterruptSprint();
        }

        void Update()
        {
            float now = Time.time;
            float dt = Time.deltaTime;

            if (game.IsEnding)
            {
                // 놓쳤을 때 연출: 신나게 달려 나가다가 마지막 구도에서 그대로 멈춘다
                // 잡혔을 때는 제자리 (붙잡혀 버둥거리는 모습은 UpdateVisuals에서)
                CurrentSpeed = !game.EndingCaught && game.EndingProgress < 1f ? config.gooseSpeed * 1.5f : 0f;
            }
            else if (game.IsOpening)
            {
                // 시작 연출: 위치는 GameManager가 옮기고, 여기서는 전력 질주하는 모습만
                CurrentSpeed = config.gooseSpeed * 1.7f;
            }
            else if (game.IsPlaying)
            {
                ChargeSprint(dt);
                float speed = (config.gooseSpeed + config.gooseSpeedRamp * game.Elapsed) * BoostMultiplier + Surge(game.Elapsed);
                if (IsHopBoosting) speed *= Mathf.Max(1f, config.gooseHopBoostMultiplier); // 장애물을 넘으면 잠깐 가속
                if (config.gooseMaxSpeed > 0f) speed = Mathf.Min(speed, config.gooseMaxSpeed); // 최대치
                if (IsStunned || IsEating)
                {
                    // 멈칫하거나 먹는 동안은 서 있고, 끝나면 조금 느려진 속도에서 회복한다 (0부터 다시 가속하는 것은 투망만)
                    speed = 0f;
                    speedRamp = Mathf.Min(speedRamp, config.gooseHitSlowFactor);
                }
                else
                {
                    if (IsSlowed) speed *= config.netSpeedMultiplier;
                    else if (BreakingAway) speed = Mathf.Max(speed, config.farmerSpeed + config.breakawayLead); // 한동안 안 맞으면 도주
                    // 아이템에 맞은 뒤에는 0에서부터 다시 빨라진다
                    speedRamp = config.gooseAccelTime <= 0f ? 1f : Mathf.MoveTowards(speedRamp, 1f, dt / config.gooseAccelTime);
                    speed *= speedRamp;
                }
                if (IsSprinting) speed = Mathf.Max(speed, config.farmerSpeed + config.sprintLead); // 전력 질주
                CurrentSpeed = speed;
                Think(now);
            }
            else
            {
                CurrentSpeed = 0f;
            }

            Vector3 p = transform.position;
            p.x = Mathf.SmoothDamp(p.x, HonkLanes.X(Lane, config.laneWidth), ref xVelocity, config.laneChangeTime * 0.6f);

            float y = 0f;
            if (hopT >= 0f)
            {
                hopT += dt / hopDuration;
                if (hopT >= 1f)
                {
                    hopT = -1f;
                    flying = false;
                }
                else y = 4f * hopHeight * hopT * (1f - hopT);
            }
            p.y = y;
            transform.position = p;

            UpdateVisuals(dt);
        }

        /// <summary>
        /// 빨라졌다 느려졌다 하는 속도 변화(m/s).
        /// 거리 흔들림 D(t) = 폭 × (0.65 sin(ft) + 0.35 (sin(2.3ft + φ) - sin φ)) 의 미분이라,
        /// 시작할 때 0에서 출발해 실제 거리가 ±폭 안에서 가까워졌다 멀어졌다 한다(평균이 한쪽으로 밀리지 않음).
        /// </summary>
        float Surge(float t)
        {
            float f = config.gooseSurgeFrequency;
            float a = 0.65f * f * Mathf.Cos(f * t);
            float b = 0.35f * 2.3f * f * Mathf.Cos(2.3f * f * t + surgePhase);
            return (a + b) * config.gooseSurgeDistance;
        }

        void Think(float now)
        {
            float z = transform.position.z;

            bool lured = now < lureUntil;

            // 장애물에 걸리지 않기: 건초더미는 폴짝, 수레는 푸드덕대며 날아서 넘는다
            var ahead = track.FindAhead(Lane, z - 0.5f, config.gooseLookAhead, true);
            if (ahead != null && hopT < 0f && ahead.Z - z < config.gooseHopTrigger)
            {
                flying = ahead.kind == ObstacleKind.Block;
                hopHeight = flying ? config.gooseHighHopHeight : config.gooseHopHeight;
                hopDuration = flying ? config.gooseFlyDuration : config.gooseHopDuration;
                hopT = 0f;
                hopBoostUntil = now + config.gooseHopBoostTime; // 뛰어넘을 때마다 잠깐 빨라진다
            }

            if (lured) return;
            Dodge(now);

            if (now >= nextLaneChange)
            {
                nextLaneChange = now + config.gooseLaneChangeInterval * Random.Range(0.6f, 1.4f);
                int dir = Lane == 0 ? 1 : Lane == HonkLanes.Count - 1 ? -1 : (Random.value < 0.5f ? -1 : 1);
                // 잡힐 만큼 가까울 때는 농부가 있는 칸으로는 옮기지 않는다
                bool intoFarmer = Cornered && Lane + dir == game.farmer.Lane;
                if (!intoFarmer) Lane += dir;
            }

            if (now >= nextDrop)
            {
                nextDrop = now + config.gooseDropInterval * Random.Range(0.7f, 1.3f);
                track.SpawnFeatherPile(Lane, z - 1.5f);
                game.Cue(new HudCue(CueType.FeatherDrop));
            }
        }

        // 잡힐 만큼 가까워졌는데 농부가 같은 칸이면 확률적으로 양옆 칸으로 피한다.
        // 투망, 옥수수에 걸린 동안은 잡을 기회로 남긴다.
        void Dodge(float now)
        {
            if (!Cornered || IsSlowed || IsEating || Lane != game.farmer.Lane || now < nextDodge) return;
            nextDodge = now + config.dodgeInterval;
            if (config.dodgeChance <= 0f || Random.value > config.dodgeChance) return;
            int side = Random.value < 0.5f ? -1 : 1;
            int candidate = Lane + side;
            if (candidate < 0 || candidate >= HonkLanes.Count) candidate = Lane - side;
            if (candidate >= 0 && candidate < HonkLanes.Count) Lane = candidate;
        }

        void FindWings()
        {
            wingL = wingR = null;
            if (!visual) return;
            var ph = visual.Find(HonkArt.PlaceholderName);
            var root = ph ? ph : visual;
            wingL = root.Find("WingL");
            wingR = root.Find("WingR");
        }

        /// <summary>기본 도형 거위의 날개: 날 때만 위아래로 빠르게 퍼덕인다.</summary>
        void FlapWings()
        {
            if (!wingL || !wingR) return;
            float angle = IsFlying ? 35f + Mathf.Sin(Time.time * config.gooseFlapSpeed) * 45f : 0f;
            wingL.localRotation = Quaternion.Euler(0f, 0f, -angle);
            wingR.localRotation = Quaternion.Euler(0f, 0f, angle);
        }

        bool IsBlocked(int lane, float z)
        {
            var o = track.FindAhead(lane, z - 1f, config.gooseLookAhead, true);
            return o != null && o.kind == ObstacleKind.Block;
        }

        int PickFreeLane(float z)
        {
            int left = Lane - 1;
            int right = Lane + 1;
            bool leftOk = left >= 0 && !IsBlocked(left, z);
            bool rightOk = right < HonkLanes.Count && !IsBlocked(right, z);
            if (leftOk && rightOk) return Random.value < 0.5f ? left : right;
            if (leftOk) return left;
            if (rightOk) return right;
            for (int l = 0; l < HonkLanes.Count; l++)
                if (!IsBlocked(l, z)) return l;
            return Lane;
        }

        GooseGlow glow;

        void UpdateVisuals(float dt)
        {
            // 잡을 수 있을 때: 모델 테두리가 노랗게 번쩍
            bool catchable = game && game.CatchReady;
            if (catchable && !glow) glow = gameObject.AddComponent<GooseGlow>();
            if (glow) glow.Set(visual, catchable);

            if (netVisual) netVisual.SetActive(IsSlowed);

            if (stunVisual)
            {
                // 기절 별은 HUD가 거위 머리 위에 그린다 (3D 공 모양 별은 쓰지 않음)
                bool stunned = false;
                if (stunVisual.gameObject.activeSelf != stunned) stunVisual.gameObject.SetActive(stunned);
                if (stunned) stunVisual.Rotate(0f, 360f * dt, 0f, Space.Self);
            }

            if (!visual) return;

            // 농부에게 붙잡혔다: 살짝 들린 채 좌우로 버둥버둥, 발은 허공에서 계속 달린다
            bool held = game && game.Celebrating;
            Quaternion heldRot = Quaternion.Euler(-10f, 0f, Mathf.Sin(Time.time * 17f) * 14f);
            Vector3 heldPos = new Vector3(0f, 0.45f + Mathf.Abs(Mathf.Sin(Time.time * 17f)) * 0.08f, 0f);

            if (anim.Active)
            {
                anim.Float(art.speedParam, CurrentSpeed);
                // 달리기 재생 배율: 멈추면 0, 평소 1 근처, 가속하면 빨라지고 투망에 걸리면 느려진다
                float rate = CurrentSpeed <= 0.01f ? 0f : Mathf.Clamp(CurrentSpeed / Mathf.Max(0.01f, config.gooseSpeed), 0.6f, 1.7f);
                if (held) rate = 1.6f;
                anim.Float(art.runRateParam, rate);
                anim.Bool(art.jumpParam, hopT >= 0f);
                anim.Bool(art.stunnedParam, IsStunned);
                anim.Bool(art.eatingParam, IsEating);
                anim.Bool(art.nettedParam, IsSlowed);
                anim.Bool(art.flyParam, IsFlying);

                // 모델에 그 동작 애니메이션이 없으면(파라미터가 없으면) 몸을 기울여서 대신 표현한다
                Quaternion tilt = Quaternion.identity;
                if (IsFlying && !anim.HasBool(art.flyParam)) tilt = Quaternion.Euler(Mathf.Lerp(-20f, 15f, hopT), 0f, 0f);
                else if (IsEating && !anim.HasBool(art.eatingParam)) tilt = Quaternion.Euler(25f, 0f, 0f);
                else if (IsStunned && !anim.HasBool(art.stunnedParam)) tilt = Quaternion.Euler(0f, Mathf.Sin(Time.time * 30f) * 15f, 0f);
                if (held) tilt = heldRot;
                float blend = dt <= 0f ? 1f : 1f - Mathf.Exp(-14f * dt);
                visual.localRotation = Quaternion.Slerp(visual.localRotation, tilt, blend);
                visual.localPosition = held ? Vector3.Lerp(visual.localPosition, heldPos, blend) : Vector3.zero;
                return;
            }

            Quaternion rot = Quaternion.identity;
            Vector3 pos = Vector3.zero;
            FlapWings();
            if (IsFlying)
            {
                // 날아오를 땐 머리를 들고, 내려올 땐 숙인다
                rot = Quaternion.Euler(Mathf.Lerp(-20f, 15f, hopT), 0f, Mathf.Sin(Time.time * 18f) * 6f);
            }
            else if (IsEating)
            {
                rot = Quaternion.Euler(25f, 0f, 0f);
            }
            else if (IsStunned)
            {
                rot = Quaternion.Euler(0f, Mathf.Sin(Time.time * 30f) * 15f, 0f);
            }
            else if (CurrentSpeed > 0f && hopT < 0f)
            {
                float rate = IsSlowed ? 9f : 16f;
                pos.y = Mathf.Abs(Mathf.Sin(Time.time * rate)) * 0.1f;
                rot = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * rate * 0.5f) * 10f);
            }

            if (held)
            {
                rot = heldRot;
                pos = heldPos;
            }
            float k = dt <= 0f ? 1f : 1f - Mathf.Exp(-14f * dt);
            visual.localRotation = Quaternion.Slerp(visual.localRotation, rot, k);
            visual.localPosition = Vector3.Lerp(visual.localPosition, pos, k);
        }
    }
}
