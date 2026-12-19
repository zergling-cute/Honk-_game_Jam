using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Honk
{
    /// <summary>
    /// 게임 소리 전부를 맡는다. 다른 스크립트를 고치지 않고 게임 상태와 이벤트를 지켜보다가
    /// Resources/Sounds 폴더의 같은 이름 파일을 재생한다. 파일이 없으면 그 소리만 조용히 넘어간다.
    /// 설정창의 소리·음악 스위치(SoundOff, MusicOff)가 켜져 있으면 해당 소리를 끈다.
    /// </summary>
    public class HonkAudio : MonoBehaviour
    {
        // 음량. 여기 두 숫자만 바꾸면 된다. 배경음은 처음의 0.75배, 효과음은 0.55배. 이모티콘과 함께 나는 소리는 효과음보다 조금 더 작다.
        const float MusicScale = 0.75f;
        const float Master = 0.55f;
        const float EmojiScale = 55f / 57f;
        const float MusicVolume = 0.55f * MusicScale;
        const float StepVolume = 0.3f * Master;
        // 화면에 이모티콘 그림이 같이 뜨는 소리들.
        static readonly HashSet<string> EmojiSounds = new HashSet<string>
        {
            "megaphoneShout", "gooseSurprised", "gooseMock", "gooseEat", "gooseSprint", "netHit", "farmerHit", "farmerMud"
        };

        // 소리별 음량 보정. 거위 이모티콘 소리는 20% 줄이고, 클릭·토글·농부 피격·만화 종이 소리는 처음보다 43% 키운다(10% 뒤에 30%).
        static readonly Dictionary<string, float> Gain = new Dictionary<string, float>
        {
            { "gooseSurprised", 0.8f }, { "gooseMock", 0.8f }, { "gooseEat", 1.6f }, { "gooseSprint", 0.8f }, { "netHit", 0.8f },
            { "buttonClick", 1.43f }, { "toggleSwitch", 1.43f }, { "farmerHit", 1.43f }, { "farmerMud", 1.43f }, { "comicPanel", 1.43f }
        };

        static HonkAudio instance;
        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        readonly HashSet<Button> hooked = new HashSet<Button>();
        readonly List<KeyValuePair<float, string>> queue = new List<KeyValuePair<float, string>>();

        AudioSource sfx, tick, music, steps;
        GameManager game;
        ItemSystem items;
        FarmerController farmer;
        GooseAI goose;
        GameObject soundOff, musicOff, popup;
        readonly GameObject[] cuts = new GameObject[3];

        string musicName = "";
        float nextScan;
        float lastIntro;
        int lastCount, lastCharges = -1, lastCuts;
        bool wasJumping, wasSprinting, wasEating, wasHopping, wasSide, wasPicture, wasPopup;
        GameState lastState = GameState.Ready;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (instance) return;
            var holder = new GameObject("HonkAudio");
            DontDestroyOnLoad(holder);
            instance = holder.AddComponent<HonkAudio>();
        }

        void Awake()
        {
            sfx = NewSource(false);
            tick = NewSource(false);
            music = NewSource(true);
            steps = NewSource(true);
            music.volume = 0f;
            steps.volume = 0f;
        }

        AudioSource NewSource(bool loop)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = loop;
            source.spatialBlend = 0f;
            return source;
        }

        AudioClip Clip(string name)
        {
            if (clips.TryGetValue(name, out var clip)) return clip;
            clip = Resources.Load<AudioClip>("Sounds/" + name);
            clips[name] = clip;
            return clip;
        }

        bool SoundOn => !soundOff || !soundOff.activeSelf;
        bool MusicOn => !musicOff || !musicOff.activeSelf;

        void Play(string name, float volume = 1f)
        {
            if (!SoundOn) return;
            var clip = Clip(name);
            if (!clip) return;
            float gain = Gain.TryGetValue(name, out var scale) ? scale : 1f;
            sfx.PlayOneShot(clip, volume * gain * Master * (EmojiSounds.Contains(name) ? EmojiScale : 1f));
        }

        void PlayLater(string name, float delay) =>
            queue.Add(new KeyValuePair<float, string>(Time.unscaledTime + delay, name));

        // ---------- 게임과 연결 ----------
        void Bind()
        {
            game = FindFirstObjectByType<GameManager>();
            if (!game) return;
            items = game.items;
            farmer = game.farmer;
            goose = game.goose;
            hooked.Clear();
            soundOff = musicOff = popup = null;
            for (int i = 0; i < cuts.Length; i++) cuts[i] = null;
            lastState = game.State;
            lastCharges = -1;
            lastCuts = 0;
            wasJumping = wasSprinting = wasEating = wasHopping = wasSide = wasPicture = wasPopup = false;

            if (items)
            {
                items.OnUsed += OnUsed;
                items.OnHit += OnHit;
                items.OnMiss += OnMiss;
                items.OnBlocked += OnBlocked;
            }
            if (farmer) farmer.OnTripped += OnTripped;
            nextScan = 0f;
        }

        void OnUsed(ItemType type)
        {
            if (type == ItemType.Net) Play("netThrow");
            else if (type == ItemType.Corn) Play("cornThrow");
            else Play("megaphoneShout");
        }

        void OnHit(ItemType type)
        {
            if (type == ItemType.Net) Play("netHit");
            else if (type == ItemType.Megaphone) PlayLater("gooseSurprised", 0.2f);
        }

        void OnMiss()
        {
            Play("netMiss");
            PlayLater("gooseMock", 0.35f);
        }

        void OnBlocked(ItemType type) => Play("itemBlocked");

        void OnTripped(Obstacle obstacle) =>
            Play(obstacle && obstacle.kind == ObstacleKind.Slow ? "farmerMud" : "farmerHit");

        // 화면의 버튼과 스위치, 만화 컷, 결과 팝업을 이름으로 찾는다. (화면은 코드로 만들어져 뒤늦게 생길 수 있다)
        void Scan()
        {
            foreach (var button in FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (!hooked.Add(button)) continue;
                string name = button.name;
                // 아이템 칸과 만화 넘기기는 제 소리가 따로 난다.
                if (name.StartsWith("Slot") || name == "Comic") continue;
                string sound = name == "Previous" || name == "Next" ? "skinChange" :
                    name == "Sound" || name == "Music" || name == "Vibration" ? "toggleSwitch" : "buttonClick";
                button.onClick.AddListener(() => Play(sound));
            }
            if (soundOff && musicOff && popup && cuts[0]) return;
            foreach (var rect in Resources.FindObjectsOfTypeAll<RectTransform>())
            {
                if (!rect.gameObject.scene.IsValid()) continue;
                switch (rect.name)
                {
                    case "SoundOff": soundOff = rect.gameObject; break;
                    case "MusicOff": musicOff = rect.gameObject; break;
                    case "Popup": popup = rect.gameObject; break;
                    case "Cut1": cuts[0] = rect.gameObject; break;
                    case "Cut2": cuts[1] = rect.gameObject; break;
                    case "Cut3": cuts[2] = rect.gameObject; break;
                }
            }
        }

        // ---------- 매 프레임 ----------
        void Update()
        {
            if (!game)
            {
                Bind();
                if (!game) return;
            }
            float now = Time.unscaledTime;
            if (now >= nextScan)
            {
                nextScan = now + 1f;
                Scan();
            }

            for (int i = queue.Count - 1; i >= 0; i--)
            {
                if (queue[i].Key > now) continue;
                Play(queue[i].Value);
                queue.RemoveAt(i);
            }

            var state = game.State;
            bool ended = state == GameState.Caught || state == GameState.Escaped;
            if (state != lastState)
            {
                if (state == GameState.Caught) PlayLater("farmerCheer", 0.25f);
                else if (state == GameState.Escaped) PlayLater("farmerFall", 0.15f);
                lastState = state;
            }

            // 로고에서 거위가 튀어나오는 순간. (config.introHonk가 들어 있으면 그쪽이 소리를 낸다)
            float intro = state == GameState.Intro ? game.IntroTime : 0f;
            if (lastIntro < GameManager.HonkAt && intro >= GameManager.HonkAt &&
                intro < GameManager.LoadingStart && !(game.config && game.config.introHonk)) Play("gooseHonk");
            lastIntro = intro;

            // 결과 그림이 뜰 때 클리어/게임오버, 팝업이 튀어나올 때 뿅.
            bool picture = ended && !game.SceneRunning;
            if (picture && !wasPicture) Play(state == GameState.Caught ? "gameClear" : "gameOver");
            wasPicture = picture;
            bool popped = picture && popup && popup.activeInHierarchy && popup.transform.localScale.x > 0.05f;
            if (popped && !wasPopup) Play("resultPopup");
            wasPopup = popped;

            // 3, 2, 1. 마지막은 조금 높은 음.
            int count = game.Countdown > 0f ? Mathf.CeilToInt(game.Countdown) : 0;
            if (count != lastCount && count > 0 && SoundOn)
            {
                var clip = Clip("countdownTick");
                tick.pitch = count == 1 ? 1.3f : 1f;
                if (clip) tick.PlayOneShot(clip, Master);
            }
            lastCount = count;

            // 만화 컷이 하나씩 붙을 때.
            int shown = 0;
            foreach (var cut in cuts) if (cut && cut.activeInHierarchy) shown++;
            if (shown > lastCuts) Play("comicPanel");
            lastCuts = shown;

            bool playing = game.IsPlaying;
            if (playing && items)
            {
                int charges = items.GetCharges(ItemType.Net) + items.GetCharges(ItemType.Megaphone) + items.GetCharges(ItemType.Corn);
                if (lastCharges >= 0 && charges > lastCharges) Play("itemPickup");
                lastCharges = charges;
            }
            else lastCharges = -1;

            bool jumping = playing && farmer && farmer.IsJumping;
            if (jumping && !wasJumping) Play("farmerJump", 0.8f);
            wasJumping = jumping;

            bool sprinting = playing && goose && goose.IsSprinting;
            if (sprinting && !wasSprinting) Play("gooseSprint");
            wasSprinting = sprinting;

            bool eating = playing && goose && goose.IsEating;
            if (eating && !wasEating) Play("gooseEat");
            wasEating = eating;

            bool hopping = playing && goose && goose.transform.position.y > 0.08f;
            if (hopping && !wasHopping) Play("gooseFlap", 0.8f);
            wasHopping = hopping;

            bool side = playing && game.SideBySide;
            if (side && !wasSide) Play("catchReady");
            wasSide = side;

            UpdateSteps(playing && !game.Escaping && !jumping && farmer && !farmer.IsStumbling);
            UpdateMusic(state, ended);
        }

        void UpdateSteps(bool running)
        {
            var clip = Clip("footsteps");
            if (!clip) return;
            if (steps.clip != clip) steps.clip = clip;
            float target = running && SoundOn ? StepVolume : 0f;
            steps.volume = Mathf.MoveTowards(steps.volume, target, Time.unscaledDeltaTime * 3f);
            if (steps.volume > 0.001f && !steps.isPlaying) steps.Play();
            else if (steps.volume <= 0.001f && steps.isPlaying) steps.Stop();
        }

        // 메인 화면은 타이틀 음악, 달리는 동안은 맵별 음악, 결과 화면에서는 음악을 줄인다.
        void UpdateMusic(GameState state, bool ended)
        {
            string want = "bgmTitle";
            if (state == GameState.Playing || ended)
            {
                int map = HonkSkins.MapSelected;
                want = map == 1 ? "bgmPlayAutumn" : map == 2 ? "bgmPlayChristmas" : "bgmPlay";
                if (!Clip(want)) want = "bgmPlay";
            }
            float level = !MusicOn ? 0f : ended ? MusicVolume * 0.25f : game.MenuOpen ? MusicVolume * 0.5f : MusicVolume;
            float dt = Time.unscaledDeltaTime;
            if (want != musicName)
            {
                // 지금 곡을 빠르게 줄인 뒤 바꾼다.
                music.volume = Mathf.MoveTowards(music.volume, 0f, dt * 2.5f);
                if (music.volume > 0.001f && music.isPlaying) return;
                musicName = want;
                music.Stop();
                music.clip = Clip(want);
                if (music.clip) music.Play();
                return;
            }
            music.volume = Mathf.MoveTowards(music.volume, level, dt * 1.5f);
            if (music.clip && !music.isPlaying && level > 0f) music.Play();
        }
    }
}
