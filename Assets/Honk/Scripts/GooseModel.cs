using UnityEngine;

namespace Honk
{
    /// <summary>
    /// 거위 리깅 모델(Resources/Goose)을 씬의 거위에 붙인다.
    /// 달리기 애니메이션은 제자리에서 재생하고, 수레를 넘을 때는 날개 뼈를 퍼덕인다.
    /// </summary>
    public class GooseModel : MonoBehaviour
    {
        const float Scale = 6f; // 원본 높이 약 0.34 → 기존 거위 높이 약 2

        Animation animationPlayer;
        AnimationState run;
        Transform hips, leftWing, rightWing;
        Vector3 hipsRest;
        float flapAngle;
        readonly System.Collections.Generic.List<Renderer> outlines = new System.Collections.Generic.List<Renderer>();
        Material outline;

        /// <summary>모델을 불러오지 못하면 경고를 남기고 null을 돌려준다.</summary>
        public static GooseModel Attach(Transform visual)
        {
            var source = Resources.Load<GameObject>("Goose/GooseModel");
            var skin = Resources.Load<Material>("Goose/GooseSkin");
            if (!source || !skin)
            {
                Debug.LogWarning("거위 모델을 불러오지 못했습니다: Resources/Goose");
                return null;
            }

            var instance = Instantiate(source, visual, false);
            instance.name = "Model";
            instance.transform.localScale *= Scale;
            // 원본 원점이 몸 뒤쪽이라, 몸통이 거위 위치(그물 중심)에 오도록 당긴다.
            instance.transform.localPosition = Vector3.back * 0.6f;
            foreach (var mesh in instance.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                mesh.sharedMaterial = skin;
                mesh.updateWhenOffscreen = true;
            }
            var model = instance.AddComponent<GooseModel>();
            model.Bind();
            model.BuildOutline();
            return model;
        }

        // 같은 스킨 메시를 한 번 더 그려 외곽선을 만든다. 뼈를 공유해서 동작이 그대로 따라온다.
        void BuildOutline()
        {
            var shader = Resources.Load<Shader>("Goose/GooseOutline");
            if (!shader) return;
            // 몸 자리 표시: 색은 안 쓰고 스텐실만 남긴다.
            var mask = new Material(shader) { renderQueue = 3000 };
            mask.SetFloat("_Width", 0f);
            mask.SetFloat("_Cull", (float)UnityEngine.Rendering.CullMode.Off);
            mask.SetFloat("_ColorMask", 0f);
            mask.SetFloat("_ZTest", (float)UnityEngine.Rendering.CompareFunction.Always);
            mask.SetFloat("_StencilComp", (float)UnityEngine.Rendering.CompareFunction.Always);
            mask.SetFloat("_StencilPass", (float)UnityEngine.Rendering.StencilOp.Replace);
            outline = new Material(shader) { renderQueue = 3001 };
            var sources = GetComponentsInChildren<SkinnedMeshRenderer>();
            foreach (var mesh in sources)
            {
                AddCopy(mesh, mask, mesh.sharedMesh);
                AddCopy(mesh, outline, Smoothed(mesh.sharedMesh));
            }
        }

        void AddCopy(SkinnedMeshRenderer mesh, Material material, Mesh shape)
        {
            var copy = new GameObject("Outline").AddComponent<SkinnedMeshRenderer>();
            copy.transform.SetParent(mesh.transform, false);
            copy.sharedMesh = shape;
            copy.bones = mesh.bones;
            copy.rootBone = mesh.rootBone;
            copy.updateWhenOffscreen = true;
            copy.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var materials = new Material[shape.subMeshCount];
            for (int i = 0; i < materials.Length; i++) materials[i] = material;
            copy.sharedMaterials = materials;
            copy.enabled = false;
            outlines.Add(copy);
        }

        // 같은 위치의 꼭짓점 법선을 평균 내야 부풀린 외곽선이 갈라지지 않는다. (FBX의 Read/Write 필요)
        static Mesh Smoothed(Mesh source)
        {
            if (!source.isReadable) return source;
            var mesh = Instantiate(source);
            var vertices = mesh.vertices;
            var normals = mesh.normals;
            var sums = new System.Collections.Generic.Dictionary<Vector3, Vector3>();
            for (int i = 0; i < vertices.Length; i++)
            {
                sums.TryGetValue(vertices[i], out var sum);
                sums[vertices[i]] = sum + normals[i];
            }
            for (int i = 0; i < vertices.Length; i++) normals[i] = sums[vertices[i]].normalized;
            mesh.normals = normals;
            return mesh;
        }

        /// <summary>농부와 나란할 때(몸을 부딪치면 잡힌다) 테두리를 반짝이게 한다.</summary>
        public void Glow(bool on)
        {
            foreach (var line in outlines) line.enabled = on;
            if (!on || !outline) return;
            float blink = 0.5f + 0.5f * Mathf.Sin(Time.time * 14f);
            var color = Color.Lerp(new Color(1f, 0.55f, 0f), new Color(1f, 0.95f, 0.1f), blink);
            color.a = 0.75f + 0.25f * blink;
            outline.SetColor("_Color", color);
            outline.SetFloat("_Width", 0.0045f + 0.0025f * blink);
        }

        void Bind()
        {
            foreach (var bone in GetComponentsInChildren<Transform>())
            {
                if (bone.name.EndsWith(":Hips")) hips = bone;
                else if (bone.name.EndsWith(":LeftArm")) leftWing = bone;
                else if (bone.name.EndsWith(":RightArm")) rightWing = bone;
            }
            animationPlayer = GetComponent<Animation>();
            if (!animationPlayer || !animationPlayer.clip) return;
            run = animationPlayer[animationPlayer.clip.name];
            run.wrapMode = WrapMode.Loop;
            animationPlayer.Play(run.name);
            animationPlayer.Sample();
            if (hips) hipsRest = transform.InverseTransformPoint(hips.position);
        }

        /// <summary>0이면 서 있고, 1이면 평소 달리기 속도.</summary>
        public void SetRunSpeed(float speed)
        {
            if (run != null) run.speed = speed;
        }

        /// <summary>수레를 넘는 진행도(0~1)에 맞춰 세 번 퍼덕인 뒤 접는다.</summary>
        public void Flap(float progress)
        {
            float open = Mathf.SmoothStep(0f, 1f, Mathf.Min(progress, 1f - progress) * 6f);
            flapAngle = (70f - 45f * Mathf.Cos(progress * 6f * Mathf.PI)) * open;
        }

        public float FlapAngle => flapAngle;

        // Animation이 뼈를 갱신한 뒤에 덮어쓴다.
        void LateUpdate()
        {
            // 일시정지 중에도 덮어쓰기가 누적되지 않도록 항상 현재 자세에서 시작한다.
            if (run != null) animationPlayer.Sample();
            if (hips)
            {
                // 원본 애니메이션의 전진 이동은 빼고 위아래 움직임만 남긴다.
                var p = transform.InverseTransformPoint(hips.position);
                p.x = hipsRest.x;
                p.z = hipsRest.z;
                hips.position = transform.TransformPoint(p);
            }
            if (flapAngle == 0f) return;
            if (leftWing) leftWing.rotation = Quaternion.AngleAxis(-flapAngle, transform.forward) * leftWing.rotation;
            if (rightWing) rightWing.rotation = Quaternion.AngleAxis(flapAngle, transform.forward) * rightWing.rotation;
        }
    }
}
