using UnityEngine;

namespace Honk
{
    /// <summary>
    /// 하늘 연출. 기본 맵: 멀리 하늘에 구름이 떠서 천천히 흘러간다. 크리스마스 맵: 눈이 내린다.
    /// 카메라를 따라다니므로 달리는 동안 늘 같은 자리에 보인다. TrackSpawner가 맵 스킨을 적용할 때 켜고 끈다.
    /// </summary>
    public class HonkWeather : MonoBehaviour
    {
        static HonkWeather instance;

        Transform clouds;
        ParticleSystem snow;
        readonly System.Collections.Generic.List<Transform> cloudList = new System.Collections.Generic.List<Transform>();
        readonly System.Collections.Generic.List<float> cloudSpeed = new System.Collections.Generic.List<float>();

        const float CloudHalfWidth = 62f; // 이 너비 안에서 좌우로 흘러가다 반대편에서 다시 나온다

        /// <summary>맵에 맞는 하늘로 바꾼다. snowing = 눈, 아니면 구름.</summary>
        public static void Set(bool snowing)
        {
            if (!Application.isPlaying) return;
            if (!instance)
            {
                var go = new GameObject("HonkWeather");
                instance = go.AddComponent<HonkWeather>();
                instance.Build();
            }
            instance.clouds.gameObject.SetActive(!snowing);
            instance.snow.gameObject.SetActive(snowing);
            if (snowing && !instance.snow.isPlaying) instance.snow.Play();
        }

        /// <summary>
        /// 메뉴·결과·일시정지처럼 UI가 덮는 화면에서는 눈을 그리지 않는다.
        /// UI가 맨 윗줄 1px을 못 덮으면 그 틈으로 눈송이가 보이기 때문이다.
        /// </summary>
        public static void Cover(bool covered)
        {
            if (instance && instance.snow) instance.snow.GetComponent<ParticleSystemRenderer>().enabled = !covered;
        }

        void Build()
        {
            // 안개(멀리 있는 것을 하늘색으로 흐리게 함)를 타지 않는 단순한 흰 재질. 빌드에 늘 들어 있는 기본 셰이더를 쓴다
            var shader = Shader.Find("Sprites/Default");
            if (!shader) shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (!shader) shader = Shader.Find("Unlit/Color");
            var white = new Material(shader) { name = "CloudWhite", color = Color.white };
            var shade = new Material(shader) { name = "CloudShade", color = new Color(0.86f, 0.92f, 0.98f) };

            clouds = new GameObject("Clouds").transform;
            clouds.SetParent(transform, false);
            var random = new System.Random(11);
            for (int i = 0; i < 9; i++)
            {
                var cloud = new GameObject("Cloud").transform;
                cloud.SetParent(clouds, false);
                float x = -CloudHalfWidth + (i + 0.5f) * (CloudHalfWidth * 2f / 9f) + Range(random, -4f, 4f);
                cloud.localPosition = new Vector3(x, Range(random, 15f, 36f), Range(random, 118f, 172f));
                float size = Range(random, 0.8f, 1.35f);
                // 납작한 공 여러 개를 겹쳐 뭉게구름 모양으로. 아래쪽 공은 살짝 어두운 색
                int puffs = random.Next(4, 7);
                for (int k = 0; k < puffs; k++)
                {
                    float along = (k - (puffs - 1) * 0.5f) * 3.4f * size;
                    float bump = 1f - Mathf.Abs(k - (puffs - 1) * 0.5f) / puffs; // 가운데가 더 크다
                    Puff(cloud, shade, new Vector3(along, -0.6f * size, 0.4f), new Vector3(6f, 2.6f, 3f) * size * (0.75f + bump * 0.5f));
                    Puff(cloud, white, new Vector3(along + Range(random, -0.6f, 0.6f), (0.6f + bump * 1.6f) * size, 0f), new Vector3(5.2f, 3.4f, 3f) * size * (0.7f + bump * 0.6f));
                }
                cloudList.Add(cloud);
                cloudSpeed.Add(Range(random, 0.7f, 1.6f));
            }

            snow = BuildSnow(shader);
        }

        static float Range(System.Random random, float min, float max) => min + (float)random.NextDouble() * (max - min);

        static void Puff(Transform parent, Material material, Vector3 position, Vector3 scale)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(go.GetComponent<Collider>());
            go.name = "Puff";
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        ParticleSystem BuildSnow(Shader shader)
        {
            var go = new GameObject("Snow");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 13f, 24f); // 카메라 앞 위쪽에서 뿌린다
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(3.5f, 5f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.1f, 0.28f);
            main.startColor = new Color(1f, 1f, 1f, 0.95f);
            main.maxParticles = 2500;
            main.gravityModifier = 0f;

            var emission = ps.emission;
            emission.rateOverTime = 420f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(34f, 1f, 60f);

            var velocity = ps.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(-0.8f, 0.8f);
            velocity.y = new ParticleSystem.MinMaxCurve(-4.2f, -2.6f);
            velocity.z = new ParticleSystem.MinMaxCurve(-0.5f, 0.5f);

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            var material = new Material(shader) { name = "Snowflake" };
            material.mainTexture = DotTexture();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return ps;
        }

        /// <summary>가장자리가 부드러운 흰 동그라미 (눈송이)</summary>
        static Texture2D DotTexture()
        {
            const int size = 32;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "Snowflake", wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(size * 0.5f, size * 0.5f)) / (size * 0.5f);
                    byte a = (byte)(Mathf.Clamp01((1f - d) * 2.2f) * 255f);
                    pixels[y * size + x] = new Color32(255, 255, 255, a);
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            return tex;
        }

        void LateUpdate()
        {
            var cam = Camera.main;
            if (!cam) return;
            // 카메라를 따라간다 (좌우는 길 가운데 기준, 높이는 땅 기준)
            transform.position = new Vector3(0f, 0f, cam.transform.position.z);

            if (!clouds.gameObject.activeSelf) return;
            float dt = Time.deltaTime;
            for (int i = 0; i < cloudList.Count; i++)
            {
                var p = cloudList[i].localPosition;
                p.x += cloudSpeed[i] * dt;
                if (p.x > CloudHalfWidth) p.x -= CloudHalfWidth * 2f;
                cloudList[i].localPosition = p;
            }
        }
    }
}
