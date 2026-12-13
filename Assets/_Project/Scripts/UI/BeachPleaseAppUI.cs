using System;
using System.Collections;
using System.Collections.Generic;
using BeachPleaseGo.AR;
using BeachPleaseGo.Core;
using BeachPleaseGo.Hunt;
using BeachPleaseGo.Progression;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace BeachPleaseGo.UI
{
    /// <summary>
    /// Complete Beach Please Go Android UI implementing all 6 Figma screens:
    /// 01 Live Map Exploration (360° swipeable map + continuous sonar & breathing beacons),
    /// 02 Main Menu Overlay (over map + swipeable toggle filters + Settings Admin/Demo drawer),
    /// 03 Mystery Point Tapped (live signal wave + launch real AR Camera Scan),
    /// 04 Artist Revealed (collectible card + interactive FE!N equalizer),
    /// 05 Catalogue (scrollable artist grid with real photos + genre filters),
    /// 06 Quests &amp; Badges (streak + claimable XP rewards).
    /// </summary>
    public class BeachPleaseAppUI : MonoBehaviour
    {
        private enum PinTier { Common, Rare, Legendary, Selected, Discovered }

        private struct MapPinSpec
        {
            public string SpotName;
            public string DistanceLabel;
            public string DropCode;
            public string RarityTitle;
            public string[] Clues;
            public float FigmaX;
            public float FigmaY;
            public PinTier Tier;
            public float Period;
            public float Phase;
        }

        private struct CatalogueEntry
        {
            public string Name;
            public string Genre;
            public string CategoryFilter;
            public string BadgeText;
            public Color Accent;
            public bool Found;
            public bool IsNew;
            public string PhotoResource;
            public BpgArtistProfile Profile;
        }

        private Canvas _canvas;
        private RectTransform _safeRoot;

        // Layer roots
        private ScrollRect _mapScrollRect;
        private RectTransform _mapHudLayer;
        private RectTransform _mainMenuOverlay;
        private RectTransform _encounterOverlay;
        private RectTransform _catalogueOverlay;
        private RectTransform _questsOverlay;
        private RectTransform _adminModal;
        private BpgArtistRevealOverlay _revealOverlay;

        // Live-updated HUD labels & bars
        private RectTransform _mapXpFill;
        private RectTransform _menuXpFill;
        private RectTransform _catProgFill;
        private TextMeshProUGUI _mapCatalogueCount;
        private TextMeshProUGUI _menuFoundStat;
        private TextMeshProUGUI _menuIndexSub;
        private TextMeshProUGUI _catFoundHeader;
        private TextMeshProUGUI _catPercentHeader;
        private TextMeshProUGUI _adminStatusText;

        // Dynamic encounter texts (updated when tapping any map pin)
        private TextMeshProUGUI _encRarityLabel;
        private TextMeshProUGUI _encDropCode;
        private TextMeshProUGUI _encLocationText;
        private TextMeshProUGUI _encPinDistance;
        private Transform _encClueChipsRow;

        // Catalogue filtering
        private readonly List<(string category, GameObject cardGo)> _catalogueCards = new List<(string, GameObject)>();
        private readonly List<(string filterName, BpgFilterChipState chip)> _catFilterChips = new List<(string, BpgFilterChipState)>();

        private readonly HashSet<string> _claimedQuests = new HashSet<string>();
        private BpgScreen _activeScreen = BpgScreen.Map;

        private const int BaseFoundCount = 14;
        private const int TotalArtists = 50;

        private void Start()
        {
            // Match Android background behind safe area to nocturnal map color
            if (Camera.main != null)
            {
                Camera.main.clearFlags = CameraClearFlags.SolidColor;
                Camera.main.backgroundColor = BpgTheme.MapBg;
            }

            _canvas = BpgUiKit.CreatePortraitCanvas("BeachPleaseGO_Canvas", 10, transform);

            // Full-bleed nocturnal canvas backdrop behind SafeArea
            var rootBg = UIFactory.CreateImage("RootBackdrop", _canvas.transform, BpgTheme.MapBg);
            UIFactory.Stretch(rootBg.rectTransform);

            // 1. Live 360° Swipeable Map (edge-to-edge full screen behind HUD and all overlays!)
            BuildSwipeableMap(_canvas.transform);

            // 2. SafeArea container for HUD & all modal overlays
            _safeRoot = BpgUiKit.CreateSafeAreaRoot(_canvas.transform);

            BuildMapHud(_safeRoot);
            BuildMainMenuOverlay(_safeRoot);
            BuildMysteryEncounterOverlay(_safeRoot);
            BuildCatalogueOverlay(_safeRoot);
            BuildQuestsOverlay(_safeRoot);
            _revealOverlay = new BpgArtistRevealOverlay(_safeRoot);
            BuildAdminModal(_safeRoot);

            PlayerProgress.Changed += RefreshDynamicProgress;
            RefreshDynamicProgress();

            // Check if returning from Hunt / CatchFlow requesting Catalogue or ArtistRevealed
            var initial = BeachPleaseNavigation.NextMainMenuScreen;
            BeachPleaseNavigation.NextMainMenuScreen = BpgScreen.Map;
            ShowScreen(initial);
        }

        private void OnDestroy()
        {
            PlayerProgress.Changed -= RefreshDynamicProgress;
        }

        private void Update()
        {
            // Handle Android hardware Back button gracefully
            if (UnityEngine.InputSystem.Keyboard.current != null &&
                UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                HandleBackNavigation();
            }
        }

        private void HandleBackNavigation()
        {
            if (_adminModal != null && _adminModal.gameObject.activeSelf)
            {
                _adminModal.gameObject.SetActive(false);
                return;
            }
            if (_activeScreen == BpgScreen.ArtistRevealed)
            {
                ShowScreen(BpgScreen.Catalogue);
            }
            else if (_activeScreen == BpgScreen.Catalogue || _activeScreen == BpgScreen.Quests)
            {
                ShowScreen(BpgScreen.MainMenu);
            }
            else if (_activeScreen != BpgScreen.Map)
            {
                ShowScreen(BpgScreen.Map);
            }
        }

        public void ShowScreen(BpgScreen screen)
        {
            _activeScreen = screen;
            _mapHudLayer.gameObject.SetActive(screen == BpgScreen.Map);
            _mainMenuOverlay.gameObject.SetActive(screen == BpgScreen.MainMenu);
            _encounterOverlay.gameObject.SetActive(screen == BpgScreen.MysteryEncounter);
            _catalogueOverlay.gameObject.SetActive(screen == BpgScreen.Catalogue);
            _questsOverlay.gameObject.SetActive(screen == BpgScreen.Quests);

            if (screen == BpgScreen.ArtistRevealed)
            {
                OpenArtistReveal(BpgArtistProfile.TravisScott);
            }
            else
            {
                _revealOverlay.Hide();
            }

            if (screen != BpgScreen.MainMenu && _adminModal != null)
            {
                _adminModal.gameObject.SetActive(false);
            }

            RefreshDynamicProgress();
        }

        private void OpenArtistReveal(BpgArtistProfile profile)
        {
            _activeScreen = BpgScreen.ArtistRevealed;
            _mapHudLayer.gameObject.SetActive(false);
            _mainMenuOverlay.gameObject.SetActive(false);
            _encounterOverlay.gameObject.SetActive(false);
            _catalogueOverlay.gameObject.SetActive(false);
            _questsOverlay.gameObject.SetActive(false);

            _revealOverlay.Show(
                profile,
                onCollect: () => ShowScreen(BpgScreen.Catalogue),
                onKeepExploring: () => ShowScreen(BpgScreen.Map));
        }

        private void OpenEncounterForPin(MapPinSpec pin)
        {
            if (_encRarityLabel != null) _encRarityLabel.text = pin.RarityTitle;
            if (_encDropCode != null) _encDropCode.text = pin.DropCode;
            if (_encLocationText != null) _encLocationText.text = $"{pin.SpotName} · {pin.DistanceLabel} from you";
            if (_encPinDistance != null) _encPinDistance.text = $"{pin.DistanceLabel} · IN RANGE";
            if (_encClueChipsRow != null && pin.Clues != null && pin.Clues.Length > 0)
            {
                for (int i = _encClueChipsRow.childCount - 1; i >= 0; i--)
                {
                    Destroy(_encClueChipsRow.GetChild(i).gameObject);
                }
                for (int i = 0; i < pin.Clues.Length; i++)
                {
                    string clue = pin.Clues[i];
                    Color? accent = clue.StartsWith("+") ? BpgTheme.BpChartreuse : (Color?)null;
                    BpgUiKit.CreateTagChip($"Clue_{i}", _encClueChipsRow, clue, accent);
                }
            }
            ShowScreen(BpgScreen.MysteryEncounter);
        }

        // =========================================================================
        // SCREEN 01: LIVE SWIPEABLE MAP + CONTINUOUS SONAR + BREATHING MYSTERY PINS
        // =========================================================================
        private void BuildSwipeableMap(Transform parent)
        {
            var scrollGo = UIFactory.CreateRect("PannableMapViewport", parent);
            UIFactory.Stretch(scrollGo);
            var vpBg = scrollGo.gameObject.AddComponent<Image>();
            vpBg.color = BpgTheme.MapBg;
            scrollGo.gameObject.AddComponent<RectMask2D>();

            _mapScrollRect = scrollGo.gameObject.AddComponent<ScrollRect>();
            _mapScrollRect.horizontal = true;
            _mapScrollRect.vertical = true;
            _mapScrollRect.movementType = ScrollRect.MovementType.Elastic;
            _mapScrollRect.elasticity = 0.08f;
            _mapScrollRect.inertia = true;
            _mapScrollRect.decelerationRate = 0.14f;
            _mapScrollRect.viewport = scrollGo;

            // Expanded 640x1140 world matching Figma's pannable world
            float worldW = BpgTheme.Px(640f);
            float worldH = BpgTheme.Px(1140f);
            var world = UIFactory.CreateRect("ExpandedCityWorld", scrollGo);
            world.anchorMin = world.anchorMax = new Vector2(0f, 1f);
            world.pivot = new Vector2(0f, 1f);
            world.sizeDelta = new Vector2(worldW, worldH);
            world.anchoredPosition = Vector2.zero;
            _mapScrollRect.content = world;

            // Base extended city map (East + South pan neighborhoods)
            var extSprite = BpgSprites.LoadFigma("Map_Extended");
            if (extSprite != null)
            {
                var extRt = UIFactory.CreateRect("ExtendedNeighborhoods", world);
                UIFactory.Stretch(extRt);
                var extImg = extRt.gameObject.AddComponent<Image>();
                extImg.sprite = extSprite;
                extImg.color = Color.white;
                extImg.raycastTarget = false;
            }

            // Primary 393x852 retina vector city canvas anchored cleanly at top-left (0, 0)
            var coreMapRt = UIFactory.CreateRect("UrbanMapCanvas", world);
            coreMapRt.anchorMin = coreMapRt.anchorMax = new Vector2(0f, 1f);
            coreMapRt.pivot = new Vector2(0f, 1f);
            coreMapRt.anchoredPosition = Vector2.zero;
            coreMapRt.sizeDelta = new Vector2(BpgTheme.Px(393f), BpgTheme.Px(852f));
            var coreMapImg = coreMapRt.gameObject.AddComponent<Image>();
            coreMapImg.sprite = BpgSprites.LoadFigma("Map_UrbanCanvas");
            coreMapImg.color = coreMapImg.sprite != null ? Color.white : BpgTheme.MapBg;
            coreMapImg.raycastTarget = false;

            // Extended neighborhood district labels
            PlaceMapText(world, "SOUND GARDEN", 454f, 528f);
            PlaceMapText(world, "EAST PAVILION", 446f, 164f);
            PlaceMapText(world, "SOUTH AMPHITHEATER", 108f, 985f);

            // Dotted purple signal-lock line from Player Beacon (190,434) to Selected Pin (256,330)
            BuildDashedLine(world, new Vector2(190f, 434f), new Vector2(256f, 330f), BpgTheme.WithAlpha(BpgTheme.SubPurpleSoft, 0.8f));

            // Player Location Beacon (center at Figma 190, 434) with continuous 4-wave lime sonar!
            BuildPlayerBeacon(world, 190f, 434f);

            // All 9 Mystery Points (6 core + 3 extended pan pins)
            var pins = new[]
            {
                new MapPinSpec { SpotName = "Arts District", DistanceLabel = "115m", DropCode = "DROP #020", RarityTitle = "COMMON MYSTERY POINT", Clues = new[] { "Pop", "Vocalist", "+150 XP" }, FigmaX = 63f, FigmaY = 245f, Tier = PinTier.Common, Period = 2.4f, Phase = 0.0f },
                new MapPinSpec { SpotName = "Riverfront", DistanceLabel = "190m", DropCode = "DROP #018", RarityTitle = "EPIC MYSTERY POINT", Clues = new[] { "Rock", "Live Band", "+200 XP" }, FigmaX = 265f, FigmaY = 215f, Tier = PinTier.Rare, Period = 2.1f, Phase = 1.1f },
                new MapPinSpec { SpotName = "Arenele Romane", DistanceLabel = "18m", DropCode = "DROP #019", RarityTitle = "EPIC MYSTERY POINT", Clues = new[] { "Rap", "Visual Artist", "+250 XP" }, FigmaX = 256f, FigmaY = 330f, Tier = PinTier.Selected, Period = 1.75f, Phase = 0.5f },
                new MapPinSpec { SpotName = "Main Stage", DistanceLabel = "KAI · FOUND", DropCode = "DROP #012", RarityTitle = "DISCOVERED ARTIST", Clues = new[] { "Street Art" }, FigmaX = 105f, FigmaY = 473f, Tier = PinTier.Discovered, Period = 2.6f, Phase = 2.0f },
                new MapPinSpec { SpotName = "Gallery Row", DistanceLabel = "280m", DropCode = "DROP #021", RarityTitle = "LEGENDARY DROP", Clues = new[] { "Headliner", "Main Stage", "+500 XP" }, FigmaX = 315f, FigmaY = 531f, Tier = PinTier.Legendary, Period = 1.95f, Phase = 1.7f },
                new MapPinSpec { SpotName = "Vinyl Quarter", DistanceLabel = "140m", DropCode = "DROP #022", RarityTitle = "COMMON MYSTERY POINT", Clues = new[] { "Trap", "Festival", "+150 XP" }, FigmaX = 61f, FigmaY = 591f, Tier = PinTier.Common, Period = 2.5f, Phase = 2.8f },
                // Extended pan area bonus mystery pins
                new MapPinSpec { SpotName = "East Pavilion", DistanceLabel = "310m", DropCode = "DROP #023", RarityTitle = "EPIC MYSTERY POINT", Clues = new[] { "Electronic", "Live DJ", "+250 XP" }, FigmaX = 505f, FigmaY = 238f, Tier = PinTier.Rare, Period = 2.2f, Phase = 0.8f },
                new MapPinSpec { SpotName = "Sound Garden", DistanceLabel = "365m", DropCode = "DROP #024", RarityTitle = "COMMON MYSTERY POINT", Clues = new[] { "Indie", "Acoustic", "+150 XP" }, FigmaX = 505f, FigmaY = 590f, Tier = PinTier.Common, Period = 2.3f, Phase = 1.9f },
                new MapPinSpec { SpotName = "South Amphitheater", DistanceLabel = "420m", DropCode = "DROP #025", RarityTitle = "LEGENDARY DROP", Clues = new[] { "Headliner", "Exclusive", "+500 XP" }, FigmaX = 225f, FigmaY = 955f, Tier = PinTier.Legendary, Period = 1.9f, Phase = 0.3f },
            };

            foreach (var pin in pins)
            {
                BuildMapPin(world, pin);
            }

            // Start scrolled cleanly at top-left (exact Figma Screen 01 framing)
            _mapScrollRect.normalizedPosition = new Vector2(0f, 1f);
        }

        private void BuildPlayerBeacon(Transform parent, float centerFigmaX, float centerFigmaY)
        {
            var rt = UIFactory.CreateRect("PlayerBeacon", parent);
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(BpgTheme.Px(centerFigmaX), -BpgTheme.Px(centerFigmaY));
            rt.sizeDelta = new Vector2(BpgTheme.Px(220f), BpgTheme.Px(220f));

            // Steady dashed discovery boundary (188px)
            var boundRt = UIFactory.CreateRect("DiscoveryBoundary", rt);
            boundRt.anchorMin = boundRt.anchorMax = new Vector2(0.5f, 0.5f);
            boundRt.sizeDelta = new Vector2(BpgTheme.Px(188f), BpgTheme.Px(188f));
            var boundFill = boundRt.gameObject.AddComponent<Image>();
            boundFill.sprite = BpgSprites.Circle();
            boundFill.color = BpgTheme.WithAlpha(BpgTheme.BpSonarLime, 0.03f);
            boundFill.raycastTarget = false;

            var boundDash = UIFactory.CreateRect("BoundaryDashed", boundRt);
            UIFactory.Stretch(boundDash);
            var dashImg = boundDash.gameObject.AddComponent<Image>();
            dashImg.sprite = BpgSprites.CircleRing(3, true, 24, 256);
            dashImg.color = BpgTheme.WithAlpha(BpgTheme.BpSonarMid, 0.36f);
            dashImg.raycastTarget = false;

            // Continuous 4-wave outward lime sonar pulse!
            var sonarGo = UIFactory.CreateRect("ContinuousSonar", rt);
            UIFactory.Stretch(sonarGo);
            var sonar = sonarGo.gameObject.AddComponent<BpgSonarPulse>();
            sonar.Configure(BpgTheme.Px(34f), BpgTheme.Px(216f), 4, 2.8f, BpgTheme.BpSonarMid, BpgTheme.BpSonarLime);

            // Directional radar cone pointing north
            var coneRt = UIFactory.CreateRect("DirectionCone", rt);
            coneRt.anchorMin = coneRt.anchorMax = new Vector2(0.5f, 0.5f);
            coneRt.sizeDelta = new Vector2(BpgTheme.Px(88f), BpgTheme.Px(88f));
            var coneImg = coneRt.gameObject.AddComponent<Image>();
            coneImg.sprite = BpgSprites.RadarCone();
            coneImg.color = BpgTheme.WithAlpha(BpgTheme.BpGreen, 0.42f);
            coneImg.raycastTarget = false;

            // Player green core + white rim + dark center dot
            var core = BpgUiKit.CreateCircle("UserCore", rt, 28f, BpgTheme.BpGreen, BpgTheme.TextPrimary, 3.2f);
            core.rectTransform.anchorMin = core.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            var dot = BpgUiKit.CreateCircle("UserDot", core.transform, 8f, BpgTheme.MapBg);
            dot.rectTransform.anchorMin = dot.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        }

        private void BuildMapPin(Transform parent, MapPinSpec spec)
        {
            Color coreFill, stroke, pillFill, pillStroke, pillText;
            float orbSize, minHalo, maxHalo;
            bool dashedHalo = false;
            bool hasInnerHalo = false;
            bool isSelected = spec.Tier == PinTier.Selected;

            switch (spec.Tier)
            {
                case PinTier.Common:
                    coreFill = BpgTheme.SubBlueDark; stroke = BpgTheme.SubBlue;
                    pillFill = BpgTheme.SurfaceGlassStrong; pillStroke = BpgTheme.SubBlue; pillText = BpgTheme.SubBlueSoft;
                    orbSize = 44f; minHalo = 52f; maxHalo = 68f;
                    break;
                case PinTier.Rare:
                    coreFill = BpgTheme.SubPurpleDark; stroke = BpgTheme.SubPurple;
                    pillFill = BpgTheme.SurfaceGlassStrong; pillStroke = BpgTheme.SubPurple; pillText = BpgTheme.SubPurpleSoft;
                    orbSize = 48f; minHalo = 56f; maxHalo = 76f;
                    break;
                case PinTier.Legendary:
                    coreFill = BpgTheme.BpLegendDark; stroke = BpgTheme.BpChartreuse;
                    pillFill = BpgTheme.SurfaceGlassStrong; pillStroke = BpgTheme.BpChartreuse; pillText = BpgTheme.BpChartreuse;
                    orbSize = 50f; minHalo = 58f; maxHalo = 80f; hasInnerHalo = true;
                    break;
                case PinTier.Selected:
                    coreFill = BpgTheme.Hex("#1E1840"); stroke = BpgTheme.SubPurpleSoft;
                    pillFill = BpgTheme.BpLime; pillStroke = BpgTheme.BpGreen; pillText = BpgTheme.TextInverse;
                    orbSize = 58f; minHalo = 74f; maxHalo = 98f; dashedHalo = true; hasInnerHalo = true;
                    break;
                default: // Discovered
                    coreFill = BpgTheme.TealFoundDark; stroke = BpgTheme.TealFound;
                    pillFill = BpgTheme.SurfaceGlassStrong; pillStroke = BpgTheme.TealFound; pillText = BpgTheme.TealFoundText;
                    orbSize = 42f; minHalo = 48f; maxHalo = 60f;
                    break;
            }

            var pinRoot = UIFactory.CreateRect($"Pin_{spec.SpotName}", parent);
            pinRoot.anchorMin = pinRoot.anchorMax = new Vector2(0f, 1f);
            pinRoot.pivot = new Vector2(0.5f, 0.5f);
            pinRoot.anchoredPosition = new Vector2(BpgTheme.Px(spec.FigmaX), -BpgTheme.Px(spec.FigmaY));
            pinRoot.sizeDelta = new Vector2(BpgTheme.Px(Mathf.Max(maxHalo + 12f, isSelected ? 124f : 86f)), BpgTheme.Px(maxHalo + 30f));

            // Invisible hit target covering the full pin + label pill
            var hitImg = pinRoot.gameObject.AddComponent<Image>();
            hitImg.color = Color.clear;
            var btn = pinRoot.gameObject.AddComponent<Button>();
            btn.targetGraphic = hitImg;
            btn.transition = Selectable.Transition.None;
            pinRoot.gameObject.AddComponent<BpgPressScale>().PressedScale = 0.93f;
            btn.onClick.AddListener(() =>
            {
                if (spec.Tier == PinTier.Discovered) ShowScreen(BpgScreen.Catalogue);
                else OpenEncounterForPin(spec);
            });

            // Halo + Orb center container
            var ringArea = UIFactory.CreateRect("BeaconRings", pinRoot);
            ringArea.anchorMin = ringArea.anchorMax = new Vector2(0.5f, 1f);
            ringArea.pivot = new Vector2(0.5f, 0.5f);
            ringArea.anchoredPosition = new Vector2(0f, -BpgTheme.Px(maxHalo * 0.5f));
            ringArea.sizeDelta = new Vector2(BpgTheme.Px(maxHalo), BpgTheme.Px(maxHalo));

            // Animated Outer Breathing Halo
            var outerRt = UIFactory.CreateRect("OuterHalo", ringArea);
            outerRt.anchorMin = outerRt.anchorMax = new Vector2(0.5f, 0.5f);
            outerRt.sizeDelta = new Vector2(BpgTheme.Px(minHalo), BpgTheme.Px(minHalo));
            var outerFill = outerRt.gameObject.AddComponent<Image>();
            outerFill.sprite = BpgSprites.Circle();
            outerFill.color = BpgTheme.WithAlpha(stroke, 0.14f);
            outerFill.raycastTarget = false;

            var outerStrokeRt = UIFactory.CreateRect("OuterStroke", outerRt);
            UIFactory.Stretch(outerStrokeRt);
            var outerStroke = outerStrokeRt.gameObject.AddComponent<Image>();
            outerStroke.sprite = BpgSprites.CircleRing(4, dashedHalo, 16, 128);
            outerStroke.color = BpgTheme.WithAlpha(stroke, 0.62f);
            outerStroke.raycastTarget = false;

            RectTransform innerRt = null;
            Image innerStroke = null;
            if (hasInnerHalo)
            {
                innerRt = UIFactory.CreateRect("InnerHalo", ringArea);
                innerRt.anchorMin = innerRt.anchorMax = new Vector2(0.5f, 0.5f);
                innerRt.sizeDelta = new Vector2(BpgTheme.Px(minHalo * 0.84f), BpgTheme.Px(minHalo * 0.84f));
                innerStroke = innerRt.gameObject.AddComponent<Image>();
                innerStroke.sprite = BpgSprites.CircleRing(3, false, 16, 128);
                innerStroke.color = BpgTheme.WithAlpha(stroke, 0.72f);
                innerStroke.raycastTarget = false;
            }

            if (spec.Tier != PinTier.Discovered)
            {
                var pulse = ringArea.gameObject.AddComponent<BpgBeaconPulse>();
                pulse.Configure(
                    outerRt, outerFill, outerStroke, innerRt, innerStroke,
                    BpgTheme.Px(minHalo), BpgTheme.Px(maxHalo), spec.Period, spec.Phase,
                    isSelected ? 0.18f : 0.14f, isSelected ? 0.82f : 0.62f);
            }

            // Solid Orb Core
            var orb = BpgUiKit.CreateCircle("MysteryOrb", ringArea, orbSize, coreFill, stroke, isSelected ? 2.2f : 1.7f);
            orb.rectTransform.anchorMin = orb.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);

            // Center Glyph (?, Star sprite, or Music Note sprite — zero missing Unicode glyphs!)
            if (spec.Tier == PinTier.Legendary)
            {
                var st = UIFactory.CreateRect("Star", orb.transform);
                st.anchorMin = st.anchorMax = new Vector2(0.5f, 0.5f);
                st.sizeDelta = new Vector2(BpgTheme.Px(22f), BpgTheme.Px(22f));
                var stImg = st.gameObject.AddComponent<Image>();
                stImg.sprite = BpgSprites.StarIcon();
                stImg.color = BpgTheme.TextPrimary;
                stImg.raycastTarget = false;
            }
            else if (spec.Tier == PinTier.Discovered)
            {
                var nt = UIFactory.CreateRect("Note", orb.transform);
                nt.anchorMin = nt.anchorMax = new Vector2(0.5f, 0.5f);
                nt.sizeDelta = new Vector2(BpgTheme.Px(19f), BpgTheme.Px(19f));
                var ntImg = nt.gameObject.AddComponent<Image>();
                ntImg.sprite = BpgSprites.MusicNoteIcon();
                ntImg.color = BpgTheme.TextPrimary;
                ntImg.raycastTarget = false;
            }
            else
            {
                var q = BpgUiKit.CreateLabel("Question", orb.transform, "?", isSelected ? 25f : 21f, BpgTheme.TextPrimary, true, TextAlignmentOptions.Center);
                UIFactory.Stretch(q.rectTransform);
            }

            // Small spark dot on Rare & Selected
            if (spec.Tier == PinTier.Rare || spec.Tier == PinTier.Selected)
            {
                var spark = BpgUiKit.CreateCircle("SparkDot", ringArea, 10f, isSelected ? BpgTheme.BpLime : BpgTheme.SubBlueSoft, BpgTheme.MapBg, 2f);
                spark.rectTransform.anchorMin = spark.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                spark.rectTransform.anchoredPosition = new Vector2(BpgTheme.Px(orbSize * 0.36f), BpgTheme.Px(orbSize * 0.36f));
            }

            // Bottom Distance / TAP TO INTERACT Pill
            string pillStr = isSelected ? "TAP TO INTERACT" : spec.DistanceLabel;
            var pill = BpgUiKit.CreateBadgePill("LabelPill", pinRoot, pillStr, pillText, pillFill, false, 9.5f, 9f, 3.5f);
            var pillBorder = pill.Find("Border")?.GetComponent<Image>();
            if (pillBorder != null) pillBorder.color = BpgTheme.WithAlpha(pillStroke, isSelected ? 0.4f : 0.6f);
            pill.anchorMin = pill.anchorMax = new Vector2(0.5f, 0f);
            pill.pivot = new Vector2(0.5f, 0f);
            pill.anchoredPosition = new Vector2(0f, BpgTheme.Px(4f));
        }

        private void BuildMapHud(Transform parent)
        {
            _mapHudLayer = UIFactory.CreateRect("Screen01_MapHUD", parent);
            UIFactory.Stretch(_mapHudLayer);

            // Top-Left Explorer Pill ("RN | Rares | LVL 7 | XP bar")
            var expPill = BpgUiKit.CreateRoundedBox("ExplorerHudPill", _mapHudLayer, BpgTheme.SurfaceGlass, 26, BpgTheme.BorderSubtle, 1.1f, true);
            expPill.rectTransform.anchorMin = expPill.rectTransform.anchorMax = new Vector2(0f, 1f);
            expPill.rectTransform.pivot = new Vector2(0f, 1f);
            expPill.rectTransform.anchoredPosition = new Vector2(BpgTheme.Px(16), -BpgTheme.Px(12));

            var expBtn = expPill.gameObject.AddComponent<Button>();
            expBtn.targetGraphic = expPill;
            expBtn.transition = Selectable.Transition.None;
            expPill.gameObject.AddComponent<BpgPressScale>();
            expBtn.onClick.AddListener(() => ShowScreen(BpgScreen.MainMenu));

            var expHlg = expPill.gameObject.AddComponent<HorizontalLayoutGroup>();
            expHlg.spacing = BpgTheme.Px(10);
            expHlg.padding = new RectOffset(
                Mathf.RoundToInt(BpgTheme.Px(6)), Mathf.RoundToInt(BpgTheme.Px(14)),
                Mathf.RoundToInt(BpgTheme.Px(6)), Mathf.RoundToInt(BpgTheme.Px(6)));
            expHlg.childAlignment = TextAnchor.MiddleLeft;
            expHlg.childControlWidth = true;
            expHlg.childControlHeight = true;
            expHlg.childForceExpandWidth = false;
            expHlg.childForceExpandHeight = false;
            var expCsf = expPill.gameObject.AddComponent<ContentSizeFitter>();
            expCsf.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            expCsf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            BpgUiKit.CreateExplorerAvatar(expPill.transform, 36f, "RN");

            var expCol = UIFactory.CreateRect("ExplorerMeta", expPill.transform);
            var ecVlg = expCol.gameObject.AddComponent<VerticalLayoutGroup>();
            ecVlg.spacing = BpgTheme.Px(4);
            ecVlg.childControlWidth = true;
            ecVlg.childControlHeight = true;
            ecVlg.childForceExpandWidth = true;
            ecVlg.childForceExpandHeight = false;

            var nameRow = UIFactory.CreateRect("NameLvlRow", expCol);
            var nlHlg = nameRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            nlHlg.spacing = BpgTheme.Px(6);
            nlHlg.childAlignment = TextAnchor.MiddleLeft;
            nlHlg.childControlWidth = true;
            nlHlg.childControlHeight = true;
            nlHlg.childForceExpandWidth = false;
            nlHlg.childForceExpandHeight = false;

            BpgUiKit.CreateLabel("Name", nameRow, "Rares", 13f, BpgTheme.TextPrimary, true);
            BpgUiKit.CreateBadgePill("Lvl", nameRow, "LVL 7", BpgTheme.SubBlueSoft, BpgTheme.WithAlpha(BpgTheme.SubBlue, 0.2f), false, 8.5f, 6f, 2f);

            var xpTrack = BpgUiKit.CreateProgressBar("XpBar", expCol, 5f, 0.77f, BpgTheme.BpChartreuse, BpgTheme.BpXpEnd, "xp_bar", out _mapXpFill);
            BpgUiKit.SetPreferredSize(xpTrack, BpgTheme.Px(98f), BpgTheme.Px(5f));

            // Floating Zone Status Pill ("• ARENELE ROMANE · 5 MYSTERY POINTS")
            var zonePill = BpgUiKit.CreateBadgePill("ZoneStatusPill", _mapHudLayer, "ARENELE ROMANE · 5 MYSTERY POINTS", BpgTheme.BpLime, BpgTheme.SurfaceGlass, true, 9.5f, 12f, 6f);
            var zpText = zonePill.GetComponentInChildren<TextMeshProUGUI>();
            if (zpText != null) zpText.color = BpgTheme.TextPrimary;
            var zpBorder = zonePill.Find("Border")?.GetComponent<Image>();
            if (zpBorder != null) zpBorder.color = BpgTheme.BorderSubtle;
            zonePill.anchorMin = zonePill.anchorMax = new Vector2(0.5f, 1f);
            zonePill.pivot = new Vector2(0.5f, 1f);
            zonePill.anchoredPosition = new Vector2(0f, -BpgTheme.Px(74));

            // Top-Right Vertical Controls Stack (Compass, Filter, Radar + "5" badge)
            var rightStack = UIFactory.CreateRect("RightControls", _mapHudLayer);
            rightStack.anchorMin = rightStack.anchorMax = new Vector2(1f, 1f);
            rightStack.pivot = new Vector2(1f, 1f);
            rightStack.anchoredPosition = new Vector2(-BpgTheme.Px(16), -BpgTheme.Px(12));
            var rsVlg = rightStack.gameObject.AddComponent<VerticalLayoutGroup>();
            rsVlg.spacing = BpgTheme.Px(10);
            rsVlg.childControlWidth = true;
            rsVlg.childControlHeight = true;
            rsVlg.childForceExpandWidth = false;
            rsVlg.childForceExpandHeight = false;
            var rsCsf = rightStack.gameObject.AddComponent<ContentSizeFitter>();
            rsCsf.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            rsCsf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            BpgUiKit.CreateCircleIconButton("CompassBtn", rightStack, 44f, BpgSprites.LoadFigma("Icon_Compass"), 21f,
                BpgTheme.SurfaceGlass, BpgTheme.BorderSubtle, Color.white, () => StartCoroutine(RecenterMapSmooth()));
            BpgUiKit.CreateCircleIconButton("FilterBtn", rightStack, 44f, BpgSprites.LoadFigma("Icon_Filter"), 20f,
                BpgTheme.SurfaceGlass, BpgTheme.BorderSubtle, Color.white, () => ShowScreen(BpgScreen.MainMenu));
            var radarBtn = BpgUiKit.CreateCircleIconButton("RadarBtn", rightStack, 44f, BpgSprites.LoadFigma("Icon_Radar"), 21f,
                BpgTheme.SurfaceGlass, BpgTheme.BorderSubtle, Color.white, () => ShowScreen(BpgScreen.MysteryEncounter));

            // Chartreuse "5" notification badge on Radar button
            var badge5 = BpgUiKit.CreateCircle("RadarCount", radarBtn.transform, 18f, BpgTheme.BpChartreuse, BpgTheme.MapBg, 1.8f);
            badge5.rectTransform.anchorMin = badge5.rectTransform.anchorMax = new Vector2(1f, 1f);
            badge5.rectTransform.anchoredPosition = new Vector2(-BpgTheme.Px(2), -BpgTheme.Px(2));
            var b5Txt = BpgUiKit.CreateLabel("5", badge5.transform, "5", 9f, BpgTheme.TextInverse, true, TextAlignmentOptions.Center);
            UIFactory.Stretch(b5Txt.rectTransform);

            // Bottom HUD Dock: Left Nearby Pill + Center Beach Please Triangle Menu Orb + Right Catalogue Pill
            var bottomDock = UIFactory.CreateRect("BottomHudDock", _mapHudLayer);
            bottomDock.anchorMin = new Vector2(0f, 0f);
            bottomDock.anchorMax = new Vector2(1f, 0f);
            bottomDock.pivot = new Vector2(0.5f, 0f);
            bottomDock.anchoredPosition = new Vector2(0f, BpgTheme.Px(14));
            bottomDock.sizeDelta = new Vector2(0f, BpgTheme.Px(96));

            // Left: NEARBY / 3 in range
            var nearbyPill = BpgUiKit.CreateRoundedBox("NearbyPill", bottomDock, BpgTheme.SurfaceGlass, 26, BpgTheme.BorderSubtle, 1.1f, true);
            nearbyPill.rectTransform.anchorMin = nearbyPill.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            nearbyPill.rectTransform.pivot = new Vector2(0f, 0.5f);
            nearbyPill.rectTransform.anchoredPosition = new Vector2(BpgTheme.Px(16), BpgTheme.Px(4));
            nearbyPill.rectTransform.sizeDelta = new Vector2(BpgTheme.Px(134), BpgTheme.Px(52));
            var nearBtn = nearbyPill.gameObject.AddComponent<Button>();
            nearBtn.targetGraphic = nearbyPill;
            nearBtn.transition = Selectable.Transition.None;
            nearbyPill.gameObject.AddComponent<BpgPressScale>();
            nearBtn.onClick.AddListener(() => ShowScreen(BpgScreen.MysteryEncounter));

            var nearHlg = nearbyPill.gameObject.AddComponent<HorizontalLayoutGroup>();
            nearHlg.spacing = BpgTheme.Px(10);
            nearHlg.padding = new RectOffset(Mathf.RoundToInt(BpgTheme.Px(12)), Mathf.RoundToInt(BpgTheme.Px(12)), 0, 0);
            nearHlg.childAlignment = TextAnchor.MiddleLeft;
            nearHlg.childControlWidth = true;
            nearHlg.childControlHeight = true;
            nearHlg.childForceExpandWidth = false;
            nearHlg.childForceExpandHeight = false;

            var dotsCluster = UIFactory.CreateRect("Dots", nearbyPill.transform);
            BpgUiKit.SetPreferredSize(dotsCluster, BpgTheme.Px(28), BpgTheme.Px(22));
            var d1 = BpgUiKit.CreateCircle("D1", dotsCluster, 10f, BpgTheme.SubBlue);
            d1.rectTransform.anchorMin = d1.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            d1.rectTransform.anchoredPosition = new Vector2(BpgTheme.Px(5), 0f);
            var d2 = BpgUiKit.CreateCircle("D2", dotsCluster, 12f, BpgTheme.SubPurpleSoft, BpgTheme.SurfaceBase, 1.5f);
            d2.rectTransform.anchorMin = d2.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            d2.rectTransform.anchoredPosition = new Vector2(BpgTheme.Px(14), BpgTheme.Px(3));
            var d3 = BpgUiKit.CreateCircle("D3", dotsCluster, 10f, BpgTheme.BpChartreuse, BpgTheme.SurfaceBase, 1.5f);
            d3.rectTransform.anchorMin = d3.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            d3.rectTransform.anchoredPosition = new Vector2(BpgTheme.Px(22), -BpgTheme.Px(2));

            var nearMeta = UIFactory.CreateRect("NearMeta", nearbyPill.transform);
            var nmVlg = nearMeta.gameObject.AddComponent<VerticalLayoutGroup>();
            nmVlg.spacing = BpgTheme.Px(1);
            nmVlg.childControlWidth = true;
            nmVlg.childControlHeight = true;
            nmVlg.childForceExpandWidth = false;
            nmVlg.childForceExpandHeight = false;
            BpgUiKit.CreateLabel("K", nearMeta, "NEARBY", 8.5f, BpgTheme.TextMuted, true, TextAlignmentOptions.Left, 0.8f);
            BpgUiKit.CreateLabel("V", nearMeta, "3 in range", 12f, BpgTheme.TextPrimary, true);

            // Right: CATALOGUE / 14 / 50
            var catPill = BpgUiKit.CreateRoundedBox("CataloguePill", bottomDock, BpgTheme.SurfaceGlass, 26, BpgTheme.BorderSubtle, 1.1f, true);
            catPill.rectTransform.anchorMin = catPill.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            catPill.rectTransform.pivot = new Vector2(1f, 0.5f);
            catPill.rectTransform.anchoredPosition = new Vector2(-BpgTheme.Px(16), BpgTheme.Px(4));
            catPill.rectTransform.sizeDelta = new Vector2(BpgTheme.Px(134), BpgTheme.Px(52));
            var catBtn = catPill.gameObject.AddComponent<Button>();
            catBtn.targetGraphic = catPill;
            catBtn.transition = Selectable.Transition.None;
            catPill.gameObject.AddComponent<BpgPressScale>();
            catBtn.onClick.AddListener(() => ShowScreen(BpgScreen.Catalogue));

            var catHlg = catPill.gameObject.AddComponent<HorizontalLayoutGroup>();
            catHlg.spacing = BpgTheme.Px(10);
            catHlg.padding = new RectOffset(Mathf.RoundToInt(BpgTheme.Px(12)), Mathf.RoundToInt(BpgTheme.Px(12)), 0, 0);
            catHlg.childAlignment = TextAnchor.MiddleLeft;
            catHlg.childControlWidth = true;
            catHlg.childControlHeight = true;
            catHlg.childForceExpandWidth = false;
            catHlg.childForceExpandHeight = false;

            var catIconCircle = BpgUiKit.CreateCircle("CatIconBg", catPill.transform, 28f, BpgTheme.WithAlpha(BpgTheme.SubPurple, 0.2f));
            BpgUiKit.SetPreferredSize(catIconCircle.rectTransform, BpgTheme.Px(28), BpgTheme.Px(28));
            var catIcRt = UIFactory.CreateRect("CatIcon", catIconCircle.transform);
            catIcRt.anchorMin = catIcRt.anchorMax = new Vector2(0.5f, 0.5f);
            catIcRt.sizeDelta = new Vector2(BpgTheme.Px(15), BpgTheme.Px(15));
            var catIcImg = catIcRt.gameObject.AddComponent<Image>();
            catIcImg.sprite = BpgSprites.LoadFigma("Icon_Catalogue") ?? BpgSprites.DiamondIcon();
            catIcImg.color = Color.white;
            catIcImg.preserveAspect = true;
            catIcImg.raycastTarget = false;

            var catMeta = UIFactory.CreateRect("CatMeta", catPill.transform);
            var cmVlg = catMeta.gameObject.AddComponent<VerticalLayoutGroup>();
            cmVlg.spacing = BpgTheme.Px(1);
            cmVlg.childControlWidth = true;
            cmVlg.childControlHeight = true;
            cmVlg.childForceExpandWidth = false;
            cmVlg.childForceExpandHeight = false;
            BpgUiKit.CreateLabel("K", catMeta, "CATALOGUE", 8.5f, BpgTheme.TextMuted, true, TextAlignmentOptions.Left, 0.7f);
            _mapCatalogueCount = BpgUiKit.CreateLabel("V", catMeta, "14 / 50", 12f, BpgTheme.TextPrimary, true);

            // Center Iconic Beach Please Triangle Menu Orb
            var orbWrap = UIFactory.CreateRect("CenterMenuOrb", bottomDock);
            orbWrap.anchorMin = orbWrap.anchorMax = new Vector2(0.5f, 0.5f);
            orbWrap.anchoredPosition = new Vector2(0f, BpgTheme.Px(12));
            orbWrap.sizeDelta = new Vector2(BpgTheme.Px(76), BpgTheme.Px(76));

            var orbOuter = BpgUiKit.CreateCircle("OuterRing", orbWrap, 74f, BpgTheme.WithAlpha(BpgTheme.SubPurple, 0.16f), BpgTheme.WithAlpha(BpgTheme.SubPurple, 0.58f), 1.3f);
            orbOuter.rectTransform.anchorMin = orbOuter.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);

            var orbCore = BpgUiKit.CreateCircle("MenuCore", orbWrap, 60f, BpgTheme.Hex("#1A173B"), BpgTheme.WithAlpha(BpgTheme.SubPurpleSoft, 0.8f), 1.8f);
            orbCore.rectTransform.anchorMin = orbCore.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            orbCore.raycastTarget = true;

            var logoRt = UIFactory.CreateRect("BeachPleaseLogo", orbCore.transform);
            logoRt.anchorMin = logoRt.anchorMax = new Vector2(0.5f, 0.5f);
            logoRt.sizeDelta = new Vector2(BpgTheme.Px(46), BpgTheme.Px(46));
            var logoImg = logoRt.gameObject.AddComponent<Image>();
            logoImg.sprite = BpgSprites.LoadFigma("BeachPleaseLogo") ?? BpgSprites.StarIcon();
            logoImg.color = Color.white;
            logoImg.preserveAspect = true;
            logoImg.raycastTarget = false;

            var orbBtn = orbWrap.gameObject.AddComponent<Button>();
            orbBtn.targetGraphic = orbCore;
            orbBtn.transition = Selectable.Transition.None;
            orbWrap.gameObject.AddComponent<BpgPressScale>().PressedScale = 0.91f;
            orbBtn.onClick.AddListener(() => ShowScreen(BpgScreen.MainMenu));

            var menuLbl = BpgUiKit.CreateLabel("MenuLbl", bottomDock, "MENU", 9f, BpgTheme.SubPurpleSoft, true, TextAlignmentOptions.Center, 1.4f);
            menuLbl.rectTransform.anchorMin = menuLbl.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            menuLbl.rectTransform.anchoredPosition = new Vector2(0f, BpgTheme.Px(2));
            menuLbl.rectTransform.sizeDelta = new Vector2(BpgTheme.Px(80), BpgTheme.Px(14));
        }

        private IEnumerator RecenterMapSmooth()
        {
            if (_mapScrollRect == null) yield break;
            Vector2 start = _mapScrollRect.normalizedPosition;
            Vector2 target = new Vector2(0f, 1f);
            float t = 0f;
            while (t < 0.3f)
            {
                t += Time.unscaledDeltaTime;
                _mapScrollRect.normalizedPosition = Vector2.Lerp(start, target, Mathf.SmoothStep(0f, 1f, t / 0.3f));
                yield return null;
            }
            _mapScrollRect.normalizedPosition = target;
        }

        // =========================================================================
        // SCREEN 02: MAIN MENU OVERLAY (FLOATING OVER THE LIVE MAP)
        // =========================================================================
        private void BuildMainMenuOverlay(Transform parent)
        {
            _mainMenuOverlay = UIFactory.CreateRect("Screen02_MainMenu", parent);
            UIFactory.Stretch(_mainMenuOverlay);

            var bg = UIFactory.CreateImage("MenuBackdrop", _mainMenuOverlay, BpgTheme.MenuBackdrop);
            UIFactory.Stretch(bg.rectTransform);

            var content = UIFactory.CreateRect("MenuContent", _mainMenuOverlay);
            UIFactory.Stretch(content, BpgTheme.Px(20), BpgTheme.Px(20), BpgTheme.Px(16), BpgTheme.Px(16));
            var vlg = content.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = BpgTheme.Px(16);
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            // Header: BEACH PLEASE GO RADAR / MAIN MENU + Settings Gear
            var hdr = UIFactory.CreateRect("MenuTopBar", content);
            var hdrHlg = hdr.gameObject.AddComponent<HorizontalLayoutGroup>();
            hdrHlg.childAlignment = TextAnchor.MiddleLeft;
            hdrHlg.childControlWidth = true;
            hdrHlg.childControlHeight = true;
            hdrHlg.childForceExpandWidth = false;
            hdrHlg.childForceExpandHeight = false;

            var brandCol = UIFactory.CreateRect("BrandCol", hdr);
            BpgUiKit.SetFlexibleWidth(brandCol, 1f);
            var bcVlg = brandCol.gameObject.AddComponent<VerticalLayoutGroup>();
            bcVlg.spacing = BpgTheme.Px(2);
            bcVlg.childControlWidth = true;
            bcVlg.childControlHeight = true;
            bcVlg.childForceExpandWidth = true;
            bcVlg.childForceExpandHeight = false;
            BpgUiKit.CreateLabel("Eyebrow", brandCol, "BEACH PLEASE GO RADAR", 10f, BpgTheme.SubBlueSoft, true, TextAlignmentOptions.Left, 1.8f);
            BpgUiKit.CreateLabel("Title", brandCol, "MAIN MENU", 25f, BpgTheme.TextPrimary, true, TextAlignmentOptions.Left, 0.8f);

            BpgUiKit.CreateCircleIconButton("SettingsBtn", hdr, 44f, BpgSprites.LoadFigma("Icon_Settings"), 20f,
                BpgTheme.SurfaceGlass, BpgTheme.BorderSubtle, Color.white, OpenAdminModal);

            // Scrollable middle menu content so compact 16:9 phones never clip the bottom Close Orb
            var menuScroll = UIFactory.CreateRect("MenuScroll", content);
            var msLe = menuScroll.gameObject.AddComponent<LayoutElement>();
            msLe.flexibleHeight = 1f;
            menuScroll.gameObject.AddComponent<Image>().color = Color.clear;
            menuScroll.gameObject.AddComponent<RectMask2D>();
            var msSr = menuScroll.gameObject.AddComponent<ScrollRect>();
            msSr.horizontal = false;
            msSr.vertical = true;
            msSr.movementType = ScrollRect.MovementType.Elastic;
            msSr.viewport = menuScroll;

            var menuBody = UIFactory.CreateRect("MenuBody", menuScroll);
            menuBody.anchorMin = new Vector2(0f, 1f);
            menuBody.anchorMax = new Vector2(1f, 1f);
            menuBody.pivot = new Vector2(0.5f, 1f);
            menuBody.offsetMin = Vector2.zero;
            menuBody.offsetMax = Vector2.zero;
            msSr.content = menuBody;
            var mbVlg = menuBody.gameObject.AddComponent<VerticalLayoutGroup>();
            mbVlg.spacing = BpgTheme.Px(16);
            mbVlg.childControlWidth = true;
            mbVlg.childControlHeight = true;
            mbVlg.childForceExpandWidth = true;
            mbVlg.childForceExpandHeight = false;
            var mbCsf = menuBody.gameObject.AddComponent<ContentSizeFitter>();
            mbCsf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // Explorer Summary Card (tap opens Quests!)
            var sumCard = BpgUiKit.CreateRoundedBox("ExplorerSummaryCard", menuBody, BpgTheme.SurfaceGlass, 20, BpgTheme.BorderIndigo, 1.1f, true);
            var sumBtn = sumCard.gameObject.AddComponent<Button>();
            sumBtn.targetGraphic = sumCard;
            sumBtn.transition = Selectable.Transition.None;
            sumCard.gameObject.AddComponent<BpgPressScale>().PressedScale = 0.98f;
            sumBtn.onClick.AddListener(() => ShowScreen(BpgScreen.Quests));

            var sumVlg = sumCard.gameObject.AddComponent<VerticalLayoutGroup>();
            sumVlg.spacing = BpgTheme.Px(14);
            sumVlg.padding = new RectOffset(
                Mathf.RoundToInt(BpgTheme.Px(16)), Mathf.RoundToInt(BpgTheme.Px(16)),
                Mathf.RoundToInt(BpgTheme.Px(16)), Mathf.RoundToInt(BpgTheme.Px(14)));
            sumVlg.childControlWidth = true;
            sumVlg.childControlHeight = true;
            sumVlg.childForceExpandWidth = true;
            sumVlg.childForceExpandHeight = false;

            var sumTop = UIFactory.CreateRect("SumTop", sumCard.transform);
            var stHlg = sumTop.gameObject.AddComponent<HorizontalLayoutGroup>();
            stHlg.spacing = BpgTheme.Px(12);
            stHlg.childAlignment = TextAnchor.MiddleLeft;
            stHlg.childControlWidth = true;
            stHlg.childControlHeight = true;
            stHlg.childForceExpandWidth = false;
            stHlg.childForceExpandHeight = false;

            BpgUiKit.CreateExplorerAvatar(sumTop, 44f, "RN");

            var sumRight = UIFactory.CreateRect("SumRight", sumTop);
            BpgUiKit.SetFlexibleWidth(sumRight, 1f);
            var srVlg = sumRight.gameObject.AddComponent<VerticalLayoutGroup>();
            srVlg.spacing = BpgTheme.Px(6);
            srVlg.childControlWidth = true;
            srVlg.childControlHeight = true;
            srVlg.childForceExpandWidth = true;
            srVlg.childForceExpandHeight = false;

            var nr = UIFactory.CreateRect("NameRow", sumRight);
            var nrHlg = nr.gameObject.AddComponent<HorizontalLayoutGroup>();
            nrHlg.childAlignment = TextAnchor.MiddleLeft;
            nrHlg.childControlWidth = true;
            nrHlg.childControlHeight = true;
            nrHlg.childForceExpandWidth = false;
            nrHlg.childForceExpandHeight = false;
            var rName = BpgUiKit.CreateLabel("Name", nr, "Rares", 16f, BpgTheme.TextPrimary, true);
            BpgUiKit.SetFlexibleWidth(rName.rectTransform, 1f);
            BpgUiKit.CreateLabel("Lvl", nr, "LVL 7", 11f, BpgTheme.SubBlueSoft, true, TextAlignmentOptions.Right, 0.8f);

            BpgUiKit.CreateProgressBar("MenuXp", sumRight, 6f, 0.80f, BpgTheme.BpChartreuse, BpgTheme.BpXpEnd, "menu_xp", out _menuXpFill);

            var sumDiv = UIFactory.CreateImage("Div", sumCard.transform, BpgTheme.WithAlpha(BpgTheme.BorderSubtle, 0.8f));
            BpgUiKit.SetPreferredSize(sumDiv.rectTransform, -1f, BpgTheme.Px(1));

            var statsRow = UIFactory.CreateRect("StatsRow", sumCard.transform);
            var statsHlg = statsRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            statsHlg.childAlignment = TextAnchor.MiddleCenter;
            statsHlg.childControlWidth = true;
            statsHlg.childControlHeight = true;
            statsHlg.childForceExpandWidth = true;
            statsHlg.childForceExpandHeight = false;

            _menuFoundStat = BuildMenuStat(statsRow, "14 / 50", "ARTISTS FOUND", BpgTheme.TextPrimary);
            BuildMenuStat(statsRow, "3", "RARE DROPS", BpgTheme.SubPurpleSoft);
            BuildMenuStat(statsRow, "6 DAYS", "EXPLORE STREAK", BpgTheme.BpChartreuse);

            // 2x2 Core Menu Glass Tiles Grid
            var gridCol = UIFactory.CreateRect("MenuGrid", menuBody);
            var gVlg = gridCol.gameObject.AddComponent<VerticalLayoutGroup>();
            gVlg.spacing = BpgTheme.Px(12);
            gVlg.childControlWidth = true;
            gVlg.childControlHeight = true;
            gVlg.childForceExpandWidth = true;
            gVlg.childForceExpandHeight = false;

            var row1 = CreateHorizRow("GridRow1", gridCol, 12f);
            _menuIndexSub = BuildMenuTile(row1, "Artist Index", "14 / 50 Discovered", "28%", BpgSprites.DiamondIcon(), BpgTheme.SubPurple, BpgTheme.SubPurpleSoft, BpgTheme.SubPurpleSoft, () => ShowScreen(BpgScreen.Catalogue));
            BuildMenuTile(row1, "Nearby Drops", "5 Mystery Signals", "LIVE", BpgSprites.TargetIcon(), BpgTheme.SubBlue, BpgTheme.SubBlueSoft, BpgTheme.SubBlueSoft, () => ShowScreen(BpgScreen.MysteryEncounter));

            var row2 = CreateHorizRow("GridRow2", gridCol, 12f);
            BuildMenuTile(row2, "Saved Gallery", "8 Favorite Artists", "PLAY", BpgSprites.MusicNoteIcon(), BpgTheme.SubIndigo, BpgTheme.SubIndigoSoft, BpgTheme.BpLime, () => ShowScreen(BpgScreen.Catalogue));
            BuildMenuTile(row2, "Quests & Badges", "2 Rewards Ready", "NEW", BpgSprites.StarIcon(), BpgTheme.BpChartreuse, BpgTheme.BpChartreuse, BpgTheme.BpChartreuse, () => ShowScreen(BpgScreen.Quests));

            // Prominent Admin AR Scan Card (opened directly from the top-left menu!)
            BuildAdminScanMenuCard(menuBody, () => SceneManager.LoadScene(SceneNames.AdminScan));

            // Swipeable RADAR DISCOVERY FILTERS
            var filterBlock = UIFactory.CreateRect("RadarFilters", menuBody);
            var fbVlg = filterBlock.gameObject.AddComponent<VerticalLayoutGroup>();
            fbVlg.spacing = BpgTheme.Px(10);
            fbVlg.childControlWidth = true;
            fbVlg.childControlHeight = true;
            fbVlg.childForceExpandWidth = true;
            fbVlg.childForceExpandHeight = false;

            BpgUiKit.CreateLabel("FilterHdr", filterBlock, "RADAR DISCOVERY FILTERS", 10f, BpgTheme.TextMuted, true, TextAlignmentOptions.Left, 1.4f);
            BuildHorizontalChipStrip(filterBlock, new[] { "All Artists", "Indie Music", "Street Art", "Visual", "Electronic", "Live DJ", "Sculpture" }, null);

            // Bottom Utility Pills (Friends Radar + Signal Boost)
            var utilRow = CreateHorizRow("UtilityRow", menuBody, 12f);
            BuildUtilityPill(utilRow, "Friends Radar", "3 exploring nearby", BpgTheme.BpLime);
            BuildUtilityPill(utilRow, "Signal Boost", "2x Rare · 14m left", BpgTheme.BpChartreuse);

            // Bottom Centered Close Orb (X + BACK TO MAP)
            var closeCol = UIFactory.CreateRect("CloseSection", content);
            var ccVlg = closeCol.gameObject.AddComponent<VerticalLayoutGroup>();
            ccVlg.spacing = BpgTheme.Px(8);
            ccVlg.childAlignment = TextAnchor.MiddleCenter;
            ccVlg.childControlWidth = false;
            ccVlg.childControlHeight = true;
            ccVlg.childForceExpandWidth = false;
            ccVlg.childForceExpandHeight = false;

            BpgUiKit.CreateCircleIconButton("CloseMenuOrb", closeCol, 60f, BpgSprites.LoadFigma("Icon_Close"), 20f,
                BpgTheme.SurfaceGlassStrong, BpgTheme.Hex("#49588F", 0.85f), Color.white, () => ShowScreen(BpgScreen.Map));
            BpgUiKit.CreateLabel("BackMapLbl", closeCol, "BACK TO MAP", 9f, BpgTheme.TextSecondary, true, TextAlignmentOptions.Center, 1.4f);

            _mainMenuOverlay.gameObject.SetActive(false);
        }

        // =========================================================================
        // SCREEN 03: MYSTERY POINT TAPPED — ENCOUNTER OVERLAY + LAUNCH REAL AR SCAN
        // =========================================================================
        private void BuildMysteryEncounterOverlay(Transform parent)
        {
            _encounterOverlay = UIFactory.CreateRect("Screen03_Encounter", parent);
            UIFactory.Stretch(_encounterOverlay);

            // Vertical darkening vignette over live map
            var vig = UIFactory.CreateImage("FocusVignette", _encounterOverlay, Color.white);
            UIFactory.Stretch(vig.rectTransform);
            vig.sprite = BpgSprites.VerticalGradient(BpgTheme.Hex("#070A15", 0.55f), BpgTheme.Hex("#070A15", 0.94f), "enc_vignette");

            // Top Nav Bar: "< Map" + "• SIGNAL LOCKED"
            var topBar = UIFactory.CreateRect("EncounterTopBar", _encounterOverlay);
            topBar.anchorMin = new Vector2(0f, 1f);
            topBar.anchorMax = new Vector2(1f, 1f);
            topBar.pivot = new Vector2(0.5f, 1f);
            topBar.anchoredPosition = new Vector2(0f, -BpgTheme.Px(12));
            topBar.sizeDelta = new Vector2(0f, BpgTheme.Px(42));
            var tbHlg = topBar.gameObject.AddComponent<HorizontalLayoutGroup>();
            tbHlg.padding = new RectOffset(Mathf.RoundToInt(BpgTheme.Px(16)), Mathf.RoundToInt(BpgTheme.Px(16)), 0, 0);
            tbHlg.childAlignment = TextAnchor.MiddleLeft;
            tbHlg.childControlWidth = true;
            tbHlg.childControlHeight = true;
            tbHlg.childForceExpandWidth = false;
            tbHlg.childForceExpandHeight = false;

            BuildBackPill(topBar, "Map", () => ShowScreen(BpgScreen.Map));
            var tbSp = UIFactory.CreateRect("Sp", topBar);
            BpgUiKit.SetFlexibleWidth(tbSp, 1f);
            BpgUiKit.CreateBadgePill("SignalLocked", topBar, "SIGNAL LOCKED", BpgTheme.BpLime, BpgTheme.WithAlpha(BpgTheme.BpOliveDark, 0.94f), true, 10f, 12f, 8f);

            // Spotlighted Pulsing Tapped Beacon in upper center (tapping launches AR too!)
            var heroPin = UIFactory.CreateRect("SpotlightBeacon", _encounterOverlay);
            heroPin.anchorMin = heroPin.anchorMax = new Vector2(0.5f, 0.72f);
            heroPin.sizeDelta = new Vector2(BpgTheme.Px(140), BpgTheme.Px(134));
            var heroHit = heroPin.gameObject.AddComponent<Image>();
            heroHit.color = Color.clear;
            var heroBtn = heroPin.gameObject.AddComponent<Button>();
            heroBtn.targetGraphic = heroHit;
            heroBtn.transition = Selectable.Transition.None;
            heroPin.gameObject.AddComponent<BpgPressScale>();
            heroBtn.onClick.AddListener(LaunchArHunt);

            var haloArea = UIFactory.CreateRect("HaloArea", heroPin);
            haloArea.anchorMin = haloArea.anchorMax = new Vector2(0.5f, 1f);
            haloArea.pivot = new Vector2(0.5f, 0.5f);
            haloArea.anchoredPosition = new Vector2(0f, -BpgTheme.Px(50));
            haloArea.sizeDelta = new Vector2(BpgTheme.Px(104), BpgTheme.Px(104));

            var oRt = UIFactory.CreateRect("OuterHalo", haloArea);
            oRt.anchorMin = oRt.anchorMax = new Vector2(0.5f, 0.5f);
            var oFill = oRt.gameObject.AddComponent<Image>();
            oFill.sprite = BpgSprites.Circle();
            oFill.color = BpgTheme.WithAlpha(BpgTheme.SubPurpleSoft, 0.16f);
            oFill.raycastTarget = false;
            var oStrRt = UIFactory.CreateRect("Stroke", oRt);
            UIFactory.Stretch(oStrRt);
            var oStr = oStrRt.gameObject.AddComponent<Image>();
            oStr.sprite = BpgSprites.CircleRing(4, true, 16, 128);
            oStr.color = BpgTheme.WithAlpha(BpgTheme.SubPurpleSoft, 0.8f);
            oStr.raycastTarget = false;

            var iRt = UIFactory.CreateRect("InnerHalo", haloArea);
            iRt.anchorMin = iRt.anchorMax = new Vector2(0.5f, 0.5f);
            var iStr = iRt.gameObject.AddComponent<Image>();
            iStr.sprite = BpgSprites.CircleRing(3, false, 16, 128);
            iStr.color = BpgTheme.WithAlpha(BpgTheme.SubPurpleSoft, 0.65f);
            iStr.raycastTarget = false;

            var pulse = haloArea.gameObject.AddComponent<BpgBeaconPulse>();
            pulse.Configure(oRt, oFill, oStr, iRt, iStr, BpgTheme.Px(76), BpgTheme.Px(102), 1.7f, 0f, 0.18f, 0.85f);

            var coreOrb = BpgUiKit.CreateCircle("CoreOrb", haloArea, 60f, BpgTheme.Hex("#1E1840"), BpgTheme.SubPurpleSoft, 2.2f);
            coreOrb.rectTransform.anchorMin = coreOrb.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            var qTxt = BpgUiKit.CreateLabel("Q", coreOrb.transform, "?", 26f, BpgTheme.TextPrimary, true, TextAlignmentOptions.Center);
            UIFactory.Stretch(qTxt.rectTransform);

            var distPill = BpgUiKit.CreateBadgePill("DistPill", heroPin, "18m · IN RANGE", BpgTheme.TextInverse, BpgTheme.BpLime, false, 10f, 12f, 4f);
            distPill.anchorMin = distPill.anchorMax = new Vector2(0.5f, 0f);
            distPill.pivot = new Vector2(0.5f, 0f);
            distPill.anchoredPosition = Vector2.zero;
            _encPinDistance = distPill.GetComponentInChildren<TextMeshProUGUI>();

            // Bottom Floating Encounter Sheet
            var sheet = BpgUiKit.CreateRoundedBox("EncounterSheet", _encounterOverlay, BpgTheme.SurfaceGlassStrong, 28, BpgTheme.BorderSubtle, 1.2f, true);
            sheet.rectTransform.anchorMin = new Vector2(0f, 0f);
            sheet.rectTransform.anchorMax = new Vector2(1f, 0f);
            sheet.rectTransform.pivot = new Vector2(0.5f, 0f);
            sheet.rectTransform.offsetMin = new Vector2(BpgTheme.Px(12), BpgTheme.Px(16));
            sheet.rectTransform.offsetMax = new Vector2(-BpgTheme.Px(12), BpgTheme.Px(16));

            var shVlg = sheet.gameObject.AddComponent<VerticalLayoutGroup>();
            shVlg.spacing = BpgTheme.Px(15);
            shVlg.padding = new RectOffset(
                Mathf.RoundToInt(BpgTheme.Px(20)), Mathf.RoundToInt(BpgTheme.Px(20)),
                Mathf.RoundToInt(BpgTheme.Px(12)), Mathf.RoundToInt(BpgTheme.Px(20)));
            shVlg.childAlignment = TextAnchor.UpperCenter;
            shVlg.childControlWidth = true;
            shVlg.childControlHeight = true;
            shVlg.childForceExpandWidth = true;
            shVlg.childForceExpandHeight = false;
            var shCsf = sheet.gameObject.AddComponent<ContentSizeFitter>();
            shCsf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // Grab bar
            var grabWrap = UIFactory.CreateRect("GrabWrap", sheet.transform);
            BpgUiKit.SetPreferredSize(grabWrap, -1f, BpgTheme.Px(5));
            var grab = BpgUiKit.CreateRoundedBox("Grab", grabWrap, BpgTheme.WithAlpha(BpgTheme.TextSecondary, 0.4f), 3, null, 0f, false);
            grab.rectTransform.anchorMin = grab.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            grab.rectTransform.sizeDelta = new Vector2(BpgTheme.Px(40), BpgTheme.Px(4));

            // Top row: "• EPIC MYSTERY POINT" + "DROP #019"
            var metaRow = UIFactory.CreateRect("MetaRow", sheet.transform);
            var mrHlg = metaRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            mrHlg.childAlignment = TextAnchor.MiddleLeft;
            mrHlg.childControlWidth = true;
            mrHlg.childControlHeight = true;
            mrHlg.childForceExpandWidth = false;
            mrHlg.childForceExpandHeight = false;

            var rPill = BpgUiKit.CreateBadgePill("EpicPill", metaRow, "EPIC MYSTERY POINT", BpgTheme.SubPurpleSoft, null, true, 10f);
            _encRarityLabel = rPill.GetComponentInChildren<TextMeshProUGUI>();
            var mrSp = UIFactory.CreateRect("Sp", metaRow);
            BpgUiKit.SetFlexibleWidth(mrSp, 1f);
            _encDropCode = BpgUiKit.CreateLabel("DropCode", metaRow, "DROP #019", 10.5f, BpgTheme.TextMuted, true, TextAlignmentOptions.Right, 0.6f);

            // Mystery Silhouette + Title
            var idRow = UIFactory.CreateRect("IdentityRow", sheet.transform);
            var idHlg = idRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            idHlg.spacing = BpgTheme.Px(14);
            idHlg.childAlignment = TextAnchor.MiddleLeft;
            idHlg.childControlWidth = true;
            idHlg.childControlHeight = true;
            idHlg.childForceExpandWidth = false;
            idHlg.childForceExpandHeight = false;

            var silCard = BpgUiKit.CreateRoundedBox("MysterySilhouette", idRow, BpgTheme.SubPurpleDark, 20, BpgTheme.BorderPurple, 1.3f, false);
            BpgUiKit.SetPreferredSize(silCard.rectTransform, BpgTheme.Px(68), BpgTheme.Px(68));
            var silIconRt = UIFactory.CreateRect("SilIcon", silCard.transform);
            silIconRt.anchorMin = silIconRt.anchorMax = new Vector2(0.5f, 0.5f);
            silIconRt.sizeDelta = new Vector2(BpgTheme.Px(38), BpgTheme.Px(38));
            var silIconImg = silIconRt.gameObject.AddComponent<Image>();
            silIconImg.sprite = BpgSprites.LoadFigma("Icon_Silhouette") ?? BpgSprites.Circle();
            silIconImg.color = Color.white;
            silIconImg.preserveAspect = true;
            silIconImg.raycastTarget = false;

            var idCol = UIFactory.CreateRect("IdCol", idRow);
            BpgUiKit.SetFlexibleWidth(idCol, 1f);
            var icVlg = idCol.gameObject.AddComponent<VerticalLayoutGroup>();
            icVlg.spacing = BpgTheme.Px(4);
            icVlg.childControlWidth = true;
            icVlg.childControlHeight = true;
            icVlg.childForceExpandWidth = true;
            icVlg.childForceExpandHeight = false;

            BpgUiKit.CreateLabel("Title", idCol, "Mystery Artist Nearby", 19.5f, BpgTheme.TextPrimary, true);
            _encLocationText = BpgUiKit.CreateLabel("Location", idCol, "Arenele Romane · 18m from you", 12.5f, BpgTheme.TextSecondary);

            // DETECTED SIGNAL CLUES Box + Live Animated 32-Bar Equalizer!
            var clueBox = BpgUiKit.CreateRoundedBox("SignalCluesPanel", sheet.transform, BpgTheme.SurfaceDark, 14, BpgTheme.BorderSubtle, 1f, false);
            var cbVlg = clueBox.gameObject.AddComponent<VerticalLayoutGroup>();
            cbVlg.spacing = BpgTheme.Px(10);
            cbVlg.padding = new RectOffset(
                Mathf.RoundToInt(BpgTheme.Px(14)), Mathf.RoundToInt(BpgTheme.Px(14)),
                Mathf.RoundToInt(BpgTheme.Px(12)), Mathf.RoundToInt(BpgTheme.Px(12)));
            cbVlg.childControlWidth = true;
            cbVlg.childControlHeight = true;
            cbVlg.childForceExpandWidth = true;
            cbVlg.childForceExpandHeight = false;

            var clueHdr = UIFactory.CreateRect("ClueHdr", clueBox.transform);
            var chHlg = clueHdr.gameObject.AddComponent<HorizontalLayoutGroup>();
            chHlg.childAlignment = TextAnchor.MiddleLeft;
            chHlg.childControlWidth = true;
            chHlg.childControlHeight = true;
            chHlg.childForceExpandWidth = false;
            chHlg.childForceExpandHeight = false;
            var clLbl = BpgUiKit.CreateLabel("Lbl", clueHdr, "DETECTED SIGNAL CLUES", 9.5f, BpgTheme.TextMuted, true, TextAlignmentOptions.Left, 1.0f);
            BpgUiKit.SetFlexibleWidth(clLbl.rectTransform, 1f);
            BpgUiKit.CreateLabel("Pct", clueHdr, "98% LOCK", 9.5f, BpgTheme.SubBlueSoft, true, TextAlignmentOptions.Right, 0.8f);

            // 32 live animated frequency bars (blue -> purple -> lime center peaks)
            var waveRow = UIFactory.CreateRect("SignalWaveform", clueBox.transform);
            BpgUiKit.SetPreferredSize(waveRow, -1f, BpgTheme.Px(26));
            var wHlg = waveRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            wHlg.spacing = BpgTheme.Px(5f);
            wHlg.childAlignment = TextAnchor.MiddleCenter;
            wHlg.childControlWidth = false;
            wHlg.childControlHeight = false;
            wHlg.childForceExpandWidth = false;
            wHlg.childForceExpandHeight = false;

            var sigBars = new List<RectTransform>(32);
            var barSprite = BpgSprites.RoundedRect(4);
            for (int i = 0; i < 32; i++)
            {
                var br = UIFactory.CreateRect($"sig_{i:00}", waveRow);
                br.sizeDelta = new Vector2(BpgTheme.Px(4f), BpgTheme.Px(12f));
                var bImg = br.gameObject.AddComponent<Image>();
                bImg.sprite = barSprite;
                bImg.type = Image.Type.Sliced;
                Color c = BpgTheme.SubBlue;
                if (i >= 10 && i <= 21) c = i % 3 == 0 ? BpgTheme.BpLime : BpgTheme.SubPurpleSoft;
                else if (i % 4 == 0) c = BpgTheme.SubPurple;
                float edgeFade = i < 3 || i > 28 ? 0.45f : 0.92f;
                bImg.color = BpgTheme.WithAlpha(c, edgeFade);
                bImg.raycastTarget = false;
                sigBars.Add(br);
            }
            var sigAnim = waveRow.gameObject.AddComponent<BpgSignalWave>();
            sigAnim.Configure(sigBars, BpgTheme.Px(4f), BpgTheme.Px(24f));

            // Clue Tag Chips (Rap · Visual Artist · +250 XP)
            var chipsRow = UIFactory.CreateRect("ClueChips", clueBox.transform);
            _encClueChipsRow = chipsRow;
            var crHlg = chipsRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            crHlg.spacing = BpgTheme.Px(8);
            crHlg.childAlignment = TextAnchor.MiddleLeft;
            crHlg.childControlWidth = true;
            crHlg.childControlHeight = true;
            crHlg.childForceExpandWidth = false;
            crHlg.childForceExpandHeight = false;

            BpgUiKit.CreateTagChip("ChipRap", chipsRow, "Rap");
            BpgUiKit.CreateTagChip("ChipVisual", chipsRow, "Visual Artist");
            BpgUiKit.CreateTagChip("ChipXp", chipsRow, "+250 XP", BpgTheme.BpChartreuse);

            // Primary Hero CTA -> Launches REAL AR Camera Scan (Hunt.unity)!
            BpgUiKit.CreatePillButton(
                "UseArCameraCta", sheet.transform, "USE AR CAMERA TO REVEAL ARTIST", 52f,
                BpgTheme.BpLime, BpgTheme.TextInverse, BpgTheme.WithAlpha(BpgTheme.BpChartreuse, 0.35f),
                LaunchArHunt, out _, out _, 13.5f, true);

            _encounterOverlay.gameObject.SetActive(false);
        }

        // =========================================================================
        // SCREEN 05: CATALOGUE — SCROLLABLE ARTIST COLLECTION + FILTERS
        // =========================================================================
        private void BuildCatalogueOverlay(Transform parent)
        {
            _catalogueOverlay = UIFactory.CreateRect("Screen05_Catalogue", parent);
            UIFactory.Stretch(_catalogueOverlay);

            var bg = UIFactory.CreateImage("CatBackdrop", _catalogueOverlay, BpgTheme.OverlayBackdrop);
            UIFactory.Stretch(bg.rectTransform);

            var layoutRoot = UIFactory.CreateRect("CatLayout", _catalogueOverlay);
            UIFactory.Stretch(layoutRoot, 0f, 0f, BpgTheme.Px(12), 0f);
            var vlg = layoutRoot.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = BpgTheme.Px(12);
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            // Top Nav Bar: "< Menu" | "CATALOGUE" | "X"
            BuildOverlayHeader(layoutRoot, "CATALOGUE", null, () => ShowScreen(BpgScreen.MainMenu), () => ShowScreen(BpgScreen.Map));

            // Collection Progress Card
            var progWrap = UIFactory.CreateRect("ProgWrap", layoutRoot);
            var pwHlg = progWrap.gameObject.AddComponent<HorizontalLayoutGroup>();
            pwHlg.padding = new RectOffset(Mathf.RoundToInt(BpgTheme.Px(18)), Mathf.RoundToInt(BpgTheme.Px(18)), 0, 0);
            pwHlg.childControlWidth = true;
            pwHlg.childControlHeight = true;

            var progCard = BpgUiKit.CreateRoundedBox("CollectionProgress", progWrap, BpgTheme.SurfaceGlass, 18, BpgTheme.BorderSubtle, 1f, false);
            var pcVlg = progCard.gameObject.AddComponent<VerticalLayoutGroup>();
            pcVlg.spacing = BpgTheme.Px(8);
            pcVlg.padding = new RectOffset(
                Mathf.RoundToInt(BpgTheme.Px(16)), Mathf.RoundToInt(BpgTheme.Px(16)),
                Mathf.RoundToInt(BpgTheme.Px(12)), Mathf.RoundToInt(BpgTheme.Px(12)));
            pcVlg.childControlWidth = true;
            pcVlg.childControlHeight = true;
            pcVlg.childForceExpandWidth = true;
            pcVlg.childForceExpandHeight = false;

            var ptRow = UIFactory.CreateRect("ProgTop", progCard.transform);
            var ptHlg = ptRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            ptHlg.childAlignment = TextAnchor.MiddleLeft;
            ptHlg.childControlWidth = true;
            ptHlg.childControlHeight = true;
            ptHlg.childForceExpandWidth = false;
            ptHlg.childForceExpandHeight = false;

            _catFoundHeader = BpgUiKit.CreateLabel("FoundTxt", ptRow, "15 / 50 Artists Found", 13.5f, BpgTheme.TextPrimary, true);
            BpgUiKit.SetFlexibleWidth(_catFoundHeader.rectTransform, 1f);
            _catPercentHeader = BpgUiKit.CreateLabel("PctTxt", ptRow, "30% · +1 NEW", 10.5f, BpgTheme.BpLime, true, TextAlignmentOptions.Right, 0.5f);

            BpgUiKit.CreateProgressBar("CatBar", progCard.transform, 6f, 0.30f, BpgTheme.BpChartreuse, BpgTheme.BpXpEnd, "cat_bar", out _catProgFill);

            // Horizontally Swipeable Filter Bar (All (15) · Rare · Electronic · Pop · Rap · Unfound (?))
            BuildCatalogueFilterBar(layoutRoot);

            // Vertically Scrollable 2-Column Artist Grid
            var scrollGo = UIFactory.CreateRect("CatalogueScroll", layoutRoot);
            var scLe = scrollGo.gameObject.AddComponent<LayoutElement>();
            scLe.flexibleHeight = 1f;
            var scBg = scrollGo.gameObject.AddComponent<Image>();
            scBg.color = Color.clear;
            scrollGo.gameObject.AddComponent<RectMask2D>();

            var sr = scrollGo.gameObject.AddComponent<ScrollRect>();
            sr.horizontal = false;
            sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Elastic;
            sr.viewport = scrollGo;

            var gridContent = UIFactory.CreateRect("GridContent", scrollGo);
            gridContent.anchorMin = new Vector2(0f, 1f);
            gridContent.anchorMax = new Vector2(1f, 1f);
            gridContent.pivot = new Vector2(0.5f, 1f);
            gridContent.offsetMin = Vector2.zero;
            gridContent.offsetMax = Vector2.zero;
            sr.content = gridContent;

            var grid = gridContent.gameObject.AddComponent<GridLayoutGroup>();
            float padX = BpgTheme.Px(18);
            float spacing = BpgTheme.Px(12);
            float cellW = (BpgTheme.RefWidth - padX * 2f - spacing) * 0.5f;
            float cellH = BpgTheme.Px(176f);
            grid.cellSize = new Vector2(cellW, cellH);
            grid.spacing = new Vector2(spacing, spacing);
            grid.padding = new RectOffset(Mathf.RoundToInt(padX), Mathf.RoundToInt(padX), Mathf.RoundToInt(BpgTheme.Px(4)), Mathf.RoundToInt(BpgTheme.Px(34)));
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 2;

            var gridCsf = gridContent.gameObject.AddComponent<ContentSizeFitter>();
            gridCsf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var entries = new[]
            {
                new CatalogueEntry { Name = "Travis Scott", Genre = "Rap", CategoryFilter = "Rap", BadgeText = "NEW · RARE", Accent = BpgTheme.SubPurpleSoft, Found = true, IsNew = true, PhotoResource = "Artist_TravisScott", Profile = BpgArtistProfile.TravisScott },
                new CatalogueEntry { Name = "Irina Rimes", Genre = "Pop", CategoryFilter = "Pop", BadgeText = "COMMON", Accent = BpgTheme.SubBlueSoft, Found = true, PhotoResource = "Artist_IrinaRimes", Profile = BpgArtistProfile.IrinaRimes },
                new CatalogueEntry { Name = "Alternosfera", Genre = "Rock", CategoryFilter = "Rare", BadgeText = "RARE", Accent = BpgTheme.SubPurpleSoft, Found = true, PhotoResource = "Artist_Alternosfera", Profile = BpgArtistProfile.Alternosfera },
                new CatalogueEntry { Name = "Albert Nbn", Genre = "Pop", CategoryFilter = "Pop", BadgeText = "COMMON", Accent = BpgTheme.SubBlueSoft, Found = true, PhotoResource = "Artist_AlbertNbn", Profile = BpgArtistProfile.AlbertNbn },
                new CatalogueEntry { Name = "MYSTERY #020", Genre = "115m · Arts District", CategoryFilter = "Unfound", BadgeText = "SIGNAL", Accent = BpgTheme.SubBlueSoft, Found = false },
                new CatalogueEntry { Name = "MYSTERY #021", Genre = "280m · Gallery Row", CategoryFilter = "Unfound", BadgeText = "LEGEND", Accent = BpgTheme.BpChartreuse, Found = false },
                new CatalogueEntry { Name = "MYSTERY #022", Genre = "Explore to unlock", CategoryFilter = "Unfound", BadgeText = "LOCKED", Accent = BpgTheme.TextMuted, Found = false },
                new CatalogueEntry { Name = "MYSTERY #023", Genre = "310m · East Pavilion", CategoryFilter = "Unfound", BadgeText = "SIGNAL", Accent = BpgTheme.SubPurpleSoft, Found = false },
            };

            _catalogueCards.Clear();
            foreach (var entry in entries)
            {
                var cardGo = BuildCatalogueCard(gridContent, entry);
                _catalogueCards.Add((entry.CategoryFilter, cardGo));
            }

            _catalogueOverlay.gameObject.SetActive(false);
        }

        private GameObject BuildCatalogueCard(Transform parent, CatalogueEntry entry)
        {
            Color borderCol = entry.IsNew ? BpgTheme.BorderPurple : (entry.Found ? BpgTheme.BorderSubtle : BpgTheme.Hex("#1F2845"));
            var card = BpgUiKit.CreateRoundedBox($"Card_{entry.Name}", parent, entry.Found ? BpgTheme.SurfaceBase : BpgTheme.SurfaceGlass, 20, borderCol, entry.IsNew ? 1.5f : 1f, true);

            var btn = card.gameObject.AddComponent<Button>();
            btn.targetGraphic = card;
            btn.transition = Selectable.Transition.None;
            card.gameObject.AddComponent<BpgPressScale>();
            btn.onClick.AddListener(() =>
            {
                if (entry.Found && entry.Profile != null) OpenArtistReveal(entry.Profile);
                else ShowScreen(BpgScreen.MysteryEncounter);
            });

            var vlg = card.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 0f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            // Cover container (118 Figma px tall)
            var coverRt = UIFactory.CreateRect("Cover", card.transform);
            BpgUiKit.SetPreferredSize(coverRt, -1f, BpgTheme.Px(118f));

            if (entry.Found && !string.IsNullOrEmpty(entry.PhotoResource))
            {
                var sprite = BpgSprites.LoadFigma(entry.PhotoResource);
                var photo = BpgUiKit.CreateCoverPhoto("PhotoMask", coverRt, sprite, 18);
                UIFactory.Stretch(photo.transform.parent.GetComponent<RectTransform>());
            }
            else
            {
                var bg = BpgUiKit.CreateRoundedBox("LockedBg", coverRt, BpgTheme.Hex("#10172A"), 18, null, 0f, false);
                UIFactory.Stretch(bg.rectTransform);

                var ring = BpgUiKit.CreateCircle("MysteryRing", coverRt, 54f, BpgTheme.WithAlpha(entry.Accent, 0.12f), BpgTheme.WithAlpha(entry.Accent, 0.55f), 1.4f);
                ring.rectTransform.anchorMin = ring.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                ring.rectTransform.anchoredPosition = new Vector2(0f, -BpgTheme.Px(4));

                var q = BpgUiKit.CreateLabel("Q", ring.transform, "?", 24f, entry.Accent, true, TextAlignmentOptions.Center);
                UIFactory.Stretch(q.rectTransform);
            }

            // Badge pill top-left for locked mystery cards & Travis NEW
            if (!entry.Found)
            {
                var pill = BpgUiKit.CreateBadgePill("Badge", coverRt, entry.BadgeText, entry.Accent, BpgTheme.WithAlpha(BpgTheme.MapBg, 0.84f), false, 8.5f, 8f, 3f);
                pill.anchorMin = pill.anchorMax = new Vector2(0f, 1f);
                pill.pivot = new Vector2(0f, 1f);
                pill.anchoredPosition = new Vector2(BpgTheme.Px(10), -BpgTheme.Px(10));
            }

            // Footer text (Name + Genre)
            var footer = UIFactory.CreateRect("Footer", card.transform);
            var fVlg = footer.gameObject.AddComponent<VerticalLayoutGroup>();
            fVlg.spacing = BpgTheme.Px(2);
            fVlg.padding = new RectOffset(
                Mathf.RoundToInt(BpgTheme.Px(12)), Mathf.RoundToInt(BpgTheme.Px(12)),
                Mathf.RoundToInt(BpgTheme.Px(10)), Mathf.RoundToInt(BpgTheme.Px(10)));
            fVlg.childControlWidth = true;
            fVlg.childControlHeight = true;
            fVlg.childForceExpandWidth = true;
            fVlg.childForceExpandHeight = false;

            BpgUiKit.CreateLabel("Name", footer, entry.Name, 13.5f, entry.Found ? BpgTheme.TextPrimary : BpgTheme.TextSecondary, true);
            BpgUiKit.CreateLabel("Genre", footer, entry.Genre, 11f, BpgTheme.TextMuted);

            return card.gameObject;
        }

        private void BuildCatalogueFilterBar(Transform parent)
        {
            var filters = new[] { ("All (15)", "All"), ("Rare", "Rare"), ("Electronic", "Electronic"), ("Pop", "Pop"), ("Rap", "Rap"), ("Unfound (?)", "Unfound") };

            var scrollRt = UIFactory.CreateRect("SwipeableCatFilters", parent);
            BpgUiKit.SetPreferredSize(scrollRt, -1f, BpgTheme.Px(38));
            scrollRt.gameObject.AddComponent<Image>().color = Color.clear;
            scrollRt.gameObject.AddComponent<RectMask2D>();

            var sr = scrollRt.gameObject.AddComponent<ScrollRect>();
            sr.horizontal = true;
            sr.vertical = false;
            sr.movementType = ScrollRect.MovementType.Elastic;
            sr.viewport = scrollRt;

            var row = UIFactory.CreateRect("ChipsRow", scrollRt);
            row.anchorMin = new Vector2(0f, 0.5f);
            row.anchorMax = new Vector2(0f, 0.5f);
            row.pivot = new Vector2(0f, 0.5f);
            row.anchoredPosition = Vector2.zero;
            sr.content = row;

            var hlg = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = BpgTheme.Px(8);
            hlg.padding = new RectOffset(Mathf.RoundToInt(BpgTheme.Px(18)), Mathf.RoundToInt(BpgTheme.Px(18)), 0, 0);
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;
            var csf = row.gameObject.AddComponent<ContentSizeFitter>();
            csf.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            _catFilterChips.Clear();
            foreach (var (label, key) in filters)
            {
                string filterKey = key;
                var btn = BpgUiKit.CreateInteractiveFilterChip("Filter_" + key, row, label, key == "All", _ => ApplyCatalogueFilter(filterKey));
                var state = btn.GetComponent<BpgFilterChipState>();
                _catFilterChips.Add((filterKey, state));
            }
        }

        private void ApplyCatalogueFilter(string selectedKey)
        {
            foreach (var (k, chip) in _catFilterChips)
            {
                chip.SetActive(k == selectedKey, false);
            }
            foreach (var (cat, cardGo) in _catalogueCards)
            {
                bool show = selectedKey == "All" || cat == selectedKey || (selectedKey == "Rare" && (cat == "Rare" || cat == "Rap"));
                cardGo.SetActive(show);
            }
        }

        // =========================================================================
        // SCREEN 06: QUESTS & BADGES — STREAK + CLAIMABLE XP REWARDS
        // =========================================================================
        private void BuildQuestsOverlay(Transform parent)
        {
            _questsOverlay = UIFactory.CreateRect("Screen06_Quests", parent);
            UIFactory.Stretch(_questsOverlay);

            var bg = UIFactory.CreateImage("QuestsBackdrop", _questsOverlay, BpgTheme.OverlayBackdrop);
            UIFactory.Stretch(bg.rectTransform);

            var layoutRoot = UIFactory.CreateRect("QuestsLayout", _questsOverlay);
            UIFactory.Stretch(layoutRoot, 0f, 0f, BpgTheme.Px(12), 0f);
            var vlg = layoutRoot.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = BpgTheme.Px(12);
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            // Top Nav Bar: "< Menu" | "Quests" | "X"
            BuildOverlayHeader(layoutRoot, "Quests", "REWARDS", () => ShowScreen(BpgScreen.MainMenu), () => ShowScreen(BpgScreen.Map));

            // Vertically Scrollable Streak + Quests List
            var scrollRt = UIFactory.CreateRect("QuestsScroll", layoutRoot);
            var scLe = scrollRt.gameObject.AddComponent<LayoutElement>();
            scLe.flexibleHeight = 1f;
            scrollRt.gameObject.AddComponent<Image>().color = Color.clear;
            scrollRt.gameObject.AddComponent<RectMask2D>();

            var sr = scrollRt.gameObject.AddComponent<ScrollRect>();
            sr.horizontal = false;
            sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Elastic;
            sr.viewport = scrollRt;

            var list = UIFactory.CreateRect("QuestsList", scrollRt);
            list.anchorMin = new Vector2(0f, 1f);
            list.anchorMax = new Vector2(1f, 1f);
            list.pivot = new Vector2(0.5f, 1f);
            list.offsetMin = Vector2.zero;
            list.offsetMax = Vector2.zero;
            sr.content = list;

            var listVlg = list.gameObject.AddComponent<VerticalLayoutGroup>();
            listVlg.spacing = BpgTheme.Px(12);
            listVlg.padding = new RectOffset(
                Mathf.RoundToInt(BpgTheme.Px(18)), Mathf.RoundToInt(BpgTheme.Px(18)),
                Mathf.RoundToInt(BpgTheme.Px(4)), Mathf.RoundToInt(BpgTheme.Px(34)));
            listVlg.childControlWidth = true;
            listVlg.childControlHeight = true;
            listVlg.childForceExpandWidth = true;
            listVlg.childForceExpandHeight = false;
            var listCsf = list.gameObject.AddComponent<ContentSizeFitter>();
            listCsf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // 6-Day Discovery Streak Card
            BuildStreakCard(list);

            // Quest Cards matching Figma Screen 06
            BuildQuestCard(list, "quest_night_owl", "Night Owl Curator", "Discover 3 artists after sunset", "3 / 3 COMPLETE", 1f, 150, true, BpgTheme.BorderQuestPurple, BpgTheme.SubPurpleSoft, false);
            BuildQuestCard(list, "quest_arenele", "Arenele Romane Signal", "Reveal an Epic Mystery Point", "1 / 1 COMPLETE", 1f, 250, true, BpgTheme.BorderQuestPurple, BpgTheme.BpLime, false);
            BuildQuestCard(list, "quest_genre", "Genre Hopper", "Collect 1 artist from each genre", "1 / 2 · 50%", 0.5f, 200, false, BpgTheme.BorderSubtle, BpgTheme.SubBlue, false);
            BuildQuestCard(list, "quest_scout", "Arts District Scout", "Walk 1.5 km with live radar active", "1.1 / 1.5 KM", 0.73f, 180, false, BpgTheme.BorderSubtle, BpgTheme.SubPurple, false);
            BuildQuestCard(list, "quest_legend", "Legend Seeker", "Reveal a Legendary Gold artist drop", "0 / 1 · TAP TO HUNT", 0.08f, 500, false, BpgTheme.BorderSubtle, BpgTheme.BpChartreuse, true);

            _questsOverlay.gameObject.SetActive(false);
        }

        private void BuildStreakCard(Transform parent)
        {
            var card = BpgUiKit.CreateRoundedBox("StreakCard", parent, BpgTheme.SurfaceGlass, 20, BpgTheme.Hex("#344372"), 1.2f, false);
            var vlg = card.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = BpgTheme.Px(12);
            vlg.padding = new RectOffset(
                Mathf.RoundToInt(BpgTheme.Px(16)), Mathf.RoundToInt(BpgTheme.Px(16)),
                Mathf.RoundToInt(BpgTheme.Px(14)), Mathf.RoundToInt(BpgTheme.Px(14)));
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var top = UIFactory.CreateRect("Top", card.transform);
            var tHlg = top.gameObject.AddComponent<HorizontalLayoutGroup>();
            tHlg.childAlignment = TextAnchor.MiddleLeft;
            tHlg.childControlWidth = true;
            tHlg.childControlHeight = true;
            tHlg.childForceExpandWidth = false;
            tHlg.childForceExpandHeight = false;

            var title = BpgUiKit.CreateLabel("Title", top, "6-Day Discovery Streak", 15f, BpgTheme.TextPrimary, true);
            BpgUiKit.SetFlexibleWidth(title.rectTransform, 1f);
            BpgUiKit.CreateLabel("Bonus", top, "DAY 7: +500 XP", 9.5f, BpgTheme.BpChartreuse, true, TextAlignmentOptions.Right, 0.6f);

            var daysRow = UIFactory.CreateRect("DaysRow", card.transform);
            var dHlg = daysRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            dHlg.spacing = BpgTheme.Px(8);
            dHlg.childAlignment = TextAnchor.MiddleCenter;
            dHlg.childControlWidth = true;
            dHlg.childControlHeight = true;
            dHlg.childForceExpandWidth = true;
            dHlg.childForceExpandHeight = false;

            var starSprite = BpgSprites.StarIcon();
            for (int i = 0; i < 7; i++)
            {
                bool done = i < 6;
                var box = BpgUiKit.CreateRoundedBox($"Day_{i + 1}", daysRow,
                    done ? BpgTheme.WithAlpha(BpgTheme.BpChartreuse, 0.14f) : BpgTheme.SurfaceElevated,
                    12, done ? BpgTheme.WithAlpha(BpgTheme.BpChartreuse, 0.65f) : BpgTheme.BorderSubtle, 1f, false);
                BpgUiKit.SetPreferredSize(box.rectTransform, BpgTheme.Px(38), BpgTheme.Px(38));

                if (done)
                {
                    var st = UIFactory.CreateRect("Star", box.transform);
                    st.anchorMin = st.anchorMax = new Vector2(0.5f, 0.5f);
                    st.sizeDelta = new Vector2(BpgTheme.Px(14), BpgTheme.Px(14));
                    var stImg = st.gameObject.AddComponent<Image>();
                    stImg.sprite = starSprite;
                    stImg.color = BpgTheme.BpChartreuse;
                    stImg.raycastTarget = false;
                }
                else
                {
                    var lbl = BpgUiKit.CreateLabel("S", box.transform, "S", 11f, BpgTheme.TextMuted, true, TextAlignmentOptions.Center);
                    UIFactory.Stretch(lbl.rectTransform);
                }
            }
        }

        private void BuildQuestCard(
            Transform parent, string questId, string title, string desc, string progressLabel,
            float progressFraction, int xpReward, bool claimable, Color borderCol, Color barCol, bool tapToHunt)
        {
            var card = BpgUiKit.CreateRoundedBox($"Quest_{questId}", parent, BpgTheme.SurfaceBase, 20, borderCol, claimable ? 1.2f : 1f, tapToHunt);
            if (tapToHunt)
            {
                var btn = card.gameObject.AddComponent<Button>();
                btn.targetGraphic = card;
                btn.transition = Selectable.Transition.None;
                card.gameObject.AddComponent<BpgPressScale>();
                btn.onClick.AddListener(() => ShowScreen(BpgScreen.Map));
            }

            var vlg = card.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = BpgTheme.Px(10);
            vlg.padding = new RectOffset(
                Mathf.RoundToInt(BpgTheme.Px(16)), Mathf.RoundToInt(BpgTheme.Px(16)),
                Mathf.RoundToInt(BpgTheme.Px(14)), Mathf.RoundToInt(BpgTheme.Px(14)));
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var top = UIFactory.CreateRect("Top", card.transform);
            var tHlg = top.gameObject.AddComponent<HorizontalLayoutGroup>();
            tHlg.spacing = BpgTheme.Px(10);
            tHlg.childAlignment = TextAnchor.MiddleLeft;
            tHlg.childControlWidth = true;
            tHlg.childControlHeight = true;
            tHlg.childForceExpandWidth = false;
            tHlg.childForceExpandHeight = false;

            var info = UIFactory.CreateRect("Info", top);
            BpgUiKit.SetFlexibleWidth(info, 1f);
            var iVlg = info.gameObject.AddComponent<VerticalLayoutGroup>();
            iVlg.spacing = BpgTheme.Px(3);
            iVlg.childControlWidth = true;
            iVlg.childControlHeight = true;
            iVlg.childForceExpandWidth = true;
            iVlg.childForceExpandHeight = false;

            BpgUiKit.CreateLabel("Title", info, title, 14.5f, BpgTheme.TextPrimary, true);
            BpgUiKit.CreateLabel("Desc", info, desc, 11.5f, BpgTheme.TextSecondary);

            if (claimable)
            {
                TextMeshProUGUI claimTxt = null;
                Image claimBg = null;
                Button claimBtn = null;
                claimBtn = BpgUiKit.CreatePillButton(
                    "ClaimBtn", top, $"CLAIM +{xpReward} XP", 32f,
                    BpgTheme.BpChartreuse, BpgTheme.TextInverse, null,
                    () =>
                    {
                        if (_claimedQuests.Add(questId))
                        {
                            PlayerProgress.AddRewards(xpReward, 0);
                            claimBg.color = BpgTheme.BpOliveDark;
                            BpgUiKit.AddBorder(claimBg.rectTransform, BpgTheme.WithAlpha(BpgTheme.BpGreen, 0.85f), 16, 1.2f);
                            claimTxt.color = BpgTheme.BpLime;
                            claimTxt.text = "CLAIMED";
                            claimBtn.interactable = false;
                        }
                    }, out claimTxt, out claimBg, 10f, true);
                BpgUiKit.SetPreferredSize(claimBg.rectTransform, BpgTheme.Px(118), BpgTheme.Px(32));
            }
            else
            {
                BpgUiKit.CreateBadgePill("XpChip", top, $"+{xpReward} XP", barCol, BpgTheme.SurfaceElevated, false, 9.5f, 10f, 5f);
            }

            // Progress Bar + Label
            var pbRow = UIFactory.CreateRect("ProgRow", card.transform);
            var pbHlg = pbRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            pbHlg.spacing = BpgTheme.Px(10);
            pbHlg.childAlignment = TextAnchor.MiddleLeft;
            pbHlg.childControlWidth = true;
            pbHlg.childControlHeight = true;
            pbHlg.childForceExpandWidth = false;
            pbHlg.childForceExpandHeight = false;

            var track = BpgUiKit.CreateProgressBar("Track", pbRow, 5f, progressFraction, barCol, barCol, "q_" + questId, out _);
            BpgUiKit.SetFlexibleWidth(track, 1f);
            BpgUiKit.CreateLabel("ProgLbl", pbRow, progressLabel, 8.5f, claimable ? barCol : BpgTheme.TextMuted, true, TextAlignmentOptions.Right, 0.4f);
        }

        // =========================================================================
        // ADMIN & DEMO BACKUP DRAWER (Accessible via Settings Gear on Main Menu)
        // Preserves 100% of Vlad's AdminScan, Quiz backup, Reset Progress & Anchors!
        // =========================================================================
        private void BuildAdminModal(Transform parent)
        {
            _adminModal = UIFactory.CreateRect("AdminDemoModal", parent);
            UIFactory.Stretch(_adminModal);

            var dim = UIFactory.CreateImage("Dim", _adminModal, BpgTheme.Hex("#05070E", 0.82f));
            UIFactory.Stretch(dim.rectTransform);
            var dimBtn = dim.gameObject.AddComponent<Button>();
            dimBtn.targetGraphic = dim;
            dimBtn.transition = Selectable.Transition.None;
            dimBtn.onClick.AddListener(() => _adminModal.gameObject.SetActive(false));

            var panel = BpgUiKit.CreateRoundedBox("AdminPanel", _adminModal, BpgTheme.SurfaceBase, 24, BpgTheme.BorderPurple, 1.4f, true);
            panel.rectTransform.anchorMin = panel.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            panel.rectTransform.sizeDelta = new Vector2(BpgTheme.Px(340), BpgTheme.Px(420));

            var vlg = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = BpgTheme.Px(12);
            vlg.padding = new RectOffset(
                Mathf.RoundToInt(BpgTheme.Px(20)), Mathf.RoundToInt(BpgTheme.Px(20)),
                Mathf.RoundToInt(BpgTheme.Px(20)), Mathf.RoundToInt(BpgTheme.Px(20)));
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            var csf = panel.gameObject.AddComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            BpgUiKit.CreateLabel("Eyebrow", panel.transform, "BEACH PLEASE GO · TOOLS", 9.5f, BpgTheme.SubBlueSoft, true, TextAlignmentOptions.Left, 1.4f);
            BpgUiKit.CreateLabel("Title", panel.transform, "AR & Demo Settings", 20f, BpgTheme.TextPrimary, true);
            _adminStatusText = BpgUiKit.CreateLabel("Status", panel.transform, "", 11.5f, BpgTheme.TextSecondary, false, TextAlignmentOptions.Left, 0f, true);

            BpgUiKit.CreatePillButton("GoHunt", panel.transform, "Open AR Camera Scan (Hunt)", 48f,
                BpgTheme.BpLime, BpgTheme.TextInverse, null, LaunchArHunt, out _, out _, 13.5f, true);

            BpgUiKit.CreatePillButton("TestQuiz", panel.transform, "Demo Backup: Launch Lyrics Quiz (No AR)", 46f,
                BpgTheme.SubPurpleDark, BpgTheme.SubPurpleSoft, BpgTheme.BorderPurple,
                () =>
                {
                    _adminModal.gameObject.SetActive(false);
                    var travis = ArtistCatalog.Get("travis_scott", "Travis Scott");
                    CatchFlow.Begin(travis, ok => RefreshDynamicProgress());
                }, out _, out _, 12.5f, true);

            BpgUiKit.CreatePillButton("GoAdmin", panel.transform, "Admin: Scan Stage (Cloud Anchors)", 46f,
                BpgTheme.SurfaceElevated, BpgTheme.TextPrimary, BpgTheme.BorderIndigo,
                () => SceneManager.LoadScene(SceneNames.AdminScan), out _, out _, 12.5f, true);

            var resetRow = CreateHorizRow("ResetRow", panel.transform, 10f);
            BpgUiKit.CreatePillButton("ResetProg", resetRow, "Reset Progress", 42f,
                BpgTheme.SurfaceDark, BpgTheme.TextSecondary, BpgTheme.BorderSubtle,
                () =>
                {
                    _claimedQuests.Clear();
                    PlayerProgress.ResetAll();
                    RefreshDynamicProgress();
                }, out _, out _, 11.5f, true);
            BpgUiKit.CreatePillButton("ForgetAnchors", resetRow, "Forget Anchors", 42f,
                BpgTheme.SurfaceDark, BpgTheme.TextSecondary, BpgTheme.BorderSubtle,
                () =>
                {
                    SpawnPointStore.ResetLocal();
                    RefreshDynamicProgress();
                }, out _, out _, 11.5f, true);

            BpgUiKit.CreatePillButton("CloseAdmin", panel.transform, "Close", 42f,
                BpgTheme.WithAlpha(BpgTheme.SurfaceBase, 0.8f), BpgTheme.TextMuted, BpgTheme.BorderSubtle,
                () => _adminModal.gameObject.SetActive(false), out _, out _, 12f, true);

            _adminModal.gameObject.SetActive(false);
        }

        private void OpenAdminModal()
        {
            RefreshDynamicProgress();
            _adminModal.gameObject.SetActive(true);
        }

        private void LaunchArHunt()
        {
            SceneManager.LoadScene(SceneNames.Hunt);
        }

        // =========================================================================
        // SHARED COMPONENT HELPERS & LIVE DATA SYNC
        // =========================================================================
        private void RefreshDynamicProgress()
        {
            var data = PlayerProgress.Data;
            int caughtReal = data.caughtArtistIds.Count;
            int displayedFound = Mathf.Clamp(BaseFoundCount + caughtReal, BaseFoundCount, TotalArtists);
            int catFound = Mathf.Clamp(15 + (caughtReal > 1 ? caughtReal - 1 : 0), 15, TotalArtists);
            float xpFrac = Mathf.Clamp01(0.76f + (data.xp % 500) / 1500f);

            if (_mapXpFill != null) _mapXpFill.anchorMax = new Vector2(xpFrac, 1f);
            if (_menuXpFill != null) _menuXpFill.anchorMax = new Vector2(xpFrac, 1f);
            if (_mapCatalogueCount != null) _mapCatalogueCount.text = $"{displayedFound} / {TotalArtists}";
            if (_menuFoundStat != null) _menuFoundStat.text = $"{displayedFound} / {TotalArtists}";
            if (_menuIndexSub != null) _menuIndexSub.text = $"{displayedFound} / {TotalArtists} Discovered";

            if (_catFoundHeader != null) _catFoundHeader.text = $"{catFound} / {TotalArtists} Artists Found";
            if (_catPercentHeader != null)
            {
                int pct = Mathf.RoundToInt(catFound * 100f / TotalArtists);
                _catPercentHeader.text = $"{pct}% · +1 NEW";
            }
            if (_catProgFill != null) _catProgFill.anchorMax = new Vector2(catFound / (float)TotalArtists, 1f);

            if (_adminStatusText != null)
            {
                int anchors = 0;
                foreach (var spot in SpawnPointStore.Spots)
                {
                    if (!string.IsNullOrEmpty(spot.cloudAnchorId)) anchors++;
                }
                _adminStatusText.text = $"Local XP: {data.xp} · Coins: {data.coins} · Caught: {caughtReal}\nCloud Anchors Ready: {anchors}/{SpawnPointStore.Spots.Count}";
            }
        }

        private static RectTransform CreateHorizRow(string name, Transform parent, float spacingFigma)
        {
            var row = UIFactory.CreateRect(name, parent);
            var hlg = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = BpgTheme.Px(spacingFigma);
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = false;
            return row;
        }

        private static TextMeshProUGUI BuildMenuStat(Transform parent, string val, string label, Color valColor)
        {
            var col = UIFactory.CreateRect("Stat_" + label, parent);
            var vlg = col.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = BpgTheme.Px(2);
            vlg.childAlignment = TextAnchor.MiddleCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var vt = BpgUiKit.CreateLabel("Val", col, val, 15f, valColor, true, TextAlignmentOptions.Center);
            BpgUiKit.CreateLabel("Lbl", col, label, 8.5f, BpgTheme.TextMuted, true, TextAlignmentOptions.Center, 0.5f);
            return vt;
        }

        private static TextMeshProUGUI BuildMenuTile(
            Transform parent, string title, string subtitle, string badge, Sprite iconSprite,
            Color boxAccent, Color iconColor, Color badgeColor, Action onClick)
        {
            var card = BpgUiKit.CreateRoundedBox("Tile_" + title, parent, BpgTheme.SurfaceGlass, 20, BpgTheme.BorderSubtle, 1f, true);
            BpgUiKit.SetPreferredSize(card.rectTransform, -1f, BpgTheme.Px(124f));

            var btn = card.gameObject.AddComponent<Button>();
            btn.targetGraphic = card;
            btn.transition = Selectable.Transition.None;
            card.gameObject.AddComponent<BpgPressScale>();
            btn.onClick.AddListener(() => onClick?.Invoke());

            var vlg = card.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = BpgTheme.Px(10);
            vlg.padding = new RectOffset(
                Mathf.RoundToInt(BpgTheme.Px(16)), Mathf.RoundToInt(BpgTheme.Px(16)),
                Mathf.RoundToInt(BpgTheme.Px(15)), Mathf.RoundToInt(BpgTheme.Px(15)));
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var top = UIFactory.CreateRect("Top", card.transform);
            var tHlg = top.gameObject.AddComponent<HorizontalLayoutGroup>();
            tHlg.childAlignment = TextAnchor.MiddleLeft;
            tHlg.childControlWidth = true;
            tHlg.childControlHeight = true;
            tHlg.childForceExpandWidth = false;
            tHlg.childForceExpandHeight = false;

            var icBox = BpgUiKit.CreateRoundedBox("IconBox", top, BpgTheme.WithAlpha(boxAccent, 0.16f), 12, BpgTheme.WithAlpha(boxAccent, 0.48f), 1f, false);
            BpgUiKit.SetPreferredSize(icBox.rectTransform, BpgTheme.Px(40), BpgTheme.Px(40));
            var icRt = UIFactory.CreateRect("Glyph", icBox.transform);
            icRt.anchorMin = icRt.anchorMax = new Vector2(0.5f, 0.5f);
            icRt.sizeDelta = new Vector2(BpgTheme.Px(20), BpgTheme.Px(20));
            var icImg = icRt.gameObject.AddComponent<Image>();
            icImg.sprite = iconSprite;
            icImg.color = iconColor;
            icImg.preserveAspect = true;
            icImg.raycastTarget = false;

            var sp = UIFactory.CreateRect("Sp", top);
            BpgUiKit.SetFlexibleWidth(sp, 1f);

            BpgUiKit.CreateBadgePill("Badge", top, badge, badgeColor, BpgTheme.SurfaceElevated, false, 9.5f, 8f, 3.5f);

            var midSp = UIFactory.CreateRect("MidSp", card.transform);
            midSp.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;

            var labels = UIFactory.CreateRect("Labels", card.transform);
            var lVlg = labels.gameObject.AddComponent<VerticalLayoutGroup>();
            lVlg.spacing = BpgTheme.Px(2);
            lVlg.childControlWidth = true;
            lVlg.childControlHeight = true;
            lVlg.childForceExpandWidth = true;
            lVlg.childForceExpandHeight = false;

            BpgUiKit.CreateLabel("Title", labels, title, 15.5f, BpgTheme.TextPrimary, true);
            return BpgUiKit.CreateLabel("Sub", labels, subtitle, 11.5f, BpgTheme.TextSecondary);
        }

        private static void BuildAdminScanMenuCard(Transform parent, Action onClick)
        {
            var card = BpgUiKit.CreateRoundedBox("Tile_AdminScan", parent, BpgTheme.SurfaceGlass, 20, BpgTheme.BorderPurple, 1.2f, true);
            var btn = card.gameObject.AddComponent<Button>();
            btn.targetGraphic = card;
            btn.transition = Selectable.Transition.None;
            card.gameObject.AddComponent<BpgPressScale>().PressedScale = 0.97f;
            btn.onClick.AddListener(() => onClick?.Invoke());

            var hlg = card.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = BpgTheme.Px(12);
            hlg.padding = new RectOffset(
                Mathf.RoundToInt(BpgTheme.Px(14)), Mathf.RoundToInt(BpgTheme.Px(14)),
                Mathf.RoundToInt(BpgTheme.Px(12)), Mathf.RoundToInt(BpgTheme.Px(12)));
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            var icBox = BpgUiKit.CreateRoundedBox("IconBox", card.transform, BpgTheme.WithAlpha(BpgTheme.BpLime, 0.14f), 12, BpgTheme.WithAlpha(BpgTheme.BpLime, 0.55f), 1.1f, false);
            BpgUiKit.SetPreferredSize(icBox.rectTransform, BpgTheme.Px(42), BpgTheme.Px(42));
            var icRt = UIFactory.CreateRect("Glyph", icBox.transform);
            icRt.anchorMin = icRt.anchorMax = new Vector2(0.5f, 0.5f);
            icRt.sizeDelta = new Vector2(BpgTheme.Px(21), BpgTheme.Px(21));
            var icImg = icRt.gameObject.AddComponent<Image>();
            icImg.sprite = BpgSprites.LoadFigma("Icon_Radar") ?? BpgSprites.TargetIcon();
            icImg.color = BpgTheme.BpLime;
            icImg.preserveAspect = true;
            icImg.raycastTarget = false;

            var col = UIFactory.CreateRect("AdminTextCol", card.transform);
            BpgUiKit.SetFlexibleWidth(col, 1f);
            var vlg = col.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = BpgTheme.Px(2);
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            BpgUiKit.CreateLabel("Title", col, "Modul Admin · Scanează zona", 14f, BpgTheme.TextPrimary, true);
            BpgUiKit.CreateLabel("Sub", col, "Scanează împrejurimile și plasează artistul AR", 10.5f, BpgTheme.TextSecondary);

            BpgUiKit.CreateBadgePill("AdminBadge", card.transform, "ADMIN", BpgTheme.BpLime,
                BpgTheme.WithAlpha(BpgTheme.BpOliveDark, 0.92f), true, 9f, 10f, 5f);
        }

        private static void BuildHorizontalChipStrip(Transform parent, string[] labels, Action<string> onTap)
        {
            var scrollRt = UIFactory.CreateRect("ChipStrip", parent);
            BpgUiKit.SetPreferredSize(scrollRt, -1f, BpgTheme.Px(36));
            scrollRt.gameObject.AddComponent<Image>().color = Color.clear;
            scrollRt.gameObject.AddComponent<RectMask2D>();

            var sr = scrollRt.gameObject.AddComponent<ScrollRect>();
            sr.horizontal = true;
            sr.vertical = false;
            sr.movementType = ScrollRect.MovementType.Elastic;
            sr.viewport = scrollRt;

            var row = UIFactory.CreateRect("Row", scrollRt);
            row.anchorMin = row.anchorMax = new Vector2(0f, 0.5f);
            row.pivot = new Vector2(0f, 0.5f);
            row.anchoredPosition = Vector2.zero;
            sr.content = row;

            var hlg = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = BpgTheme.Px(8);
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;
            var csf = row.gameObject.AddComponent<ContentSizeFitter>();
            csf.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            for (int i = 0; i < labels.Length; i++)
            {
                string lbl = labels[i];
                BpgUiKit.CreateInteractiveFilterChip("Chip_" + lbl, row, lbl, i == 0, _ => onTap?.Invoke(lbl));
            }
        }

        private static void BuildUtilityPill(Transform parent, string title, string meta, Color dotColor)
        {
            var pill = BpgUiKit.CreateRoundedBox("Util_" + title, parent, BpgTheme.SurfaceGlass, 14, BpgTheme.BorderSubtle, 1f, false);
            var hlg = pill.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = BpgTheme.Px(10);
            hlg.padding = new RectOffset(
                Mathf.RoundToInt(BpgTheme.Px(14)), Mathf.RoundToInt(BpgTheme.Px(12)),
                Mathf.RoundToInt(BpgTheme.Px(12)), Mathf.RoundToInt(BpgTheme.Px(12)));
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            var dot = BpgUiKit.CreateCircle("Dot", pill.transform, 8f, dotColor);
            BpgUiKit.SetPreferredSize(dot.rectTransform, BpgTheme.Px(8), BpgTheme.Px(8));

            var col = UIFactory.CreateRect("Col", pill.transform);
            BpgUiKit.SetFlexibleWidth(col, 1f);
            var vlg = col.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = BpgTheme.Px(1);
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            BpgUiKit.CreateLabel("T", col, title, 12.5f, BpgTheme.TextPrimary, true);
            BpgUiKit.CreateLabel("M", col, meta, 10.5f, BpgTheme.TextSecondary);
        }

        private static void BuildOverlayHeader(Transform parent, string title, string eyebrow, Action onMenu, Action onClose)
        {
            var bar = UIFactory.CreateRect("OverlayHeader", parent);
            BpgUiKit.SetPreferredSize(bar, -1f, BpgTheme.Px(46));
            var hlg = bar.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(Mathf.RoundToInt(BpgTheme.Px(18)), Mathf.RoundToInt(BpgTheme.Px(18)), 0, 0);
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            BuildBackPill(bar, "Menu", onMenu);

            var mid = UIFactory.CreateRect("MidTitle", bar);
            BpgUiKit.SetFlexibleWidth(mid, 1f);
            var mVlg = mid.gameObject.AddComponent<VerticalLayoutGroup>();
            mVlg.spacing = BpgTheme.Px(1);
            mVlg.childAlignment = TextAnchor.MiddleCenter;
            mVlg.childControlWidth = true;
            mVlg.childControlHeight = true;
            mVlg.childForceExpandWidth = true;
            mVlg.childForceExpandHeight = false;

            if (!string.IsNullOrEmpty(eyebrow))
            {
                BpgUiKit.CreateLabel("Eyebrow", mid, eyebrow, 8.5f, BpgTheme.SubPurpleSoft, true, TextAlignmentOptions.Center, 1.5f);
            }
            BpgUiKit.CreateLabel("Title", mid, title, 18f, BpgTheme.TextPrimary, true, TextAlignmentOptions.Center, 0.8f);

            BpgUiKit.CreateCircleIconButton("CloseToMap", bar, 38f, BpgSprites.LoadFigma("Icon_Close"), 15f,
                BpgTheme.SurfaceGlass, BpgTheme.BorderSubtle, Color.white, onClose);
        }

        private static void BuildBackPill(Transform parent, string label, Action onClick)
        {
            var bg = BpgUiKit.CreateRoundedBox("BackPill_" + label, parent, BpgTheme.SurfaceGlass, 20, BpgTheme.BorderSubtle, 1.1f, true);
            var btn = bg.gameObject.AddComponent<Button>();
            btn.targetGraphic = bg;
            btn.transition = Selectable.Transition.None;
            bg.gameObject.AddComponent<BpgPressScale>();
            btn.onClick.AddListener(() => onClick?.Invoke());

            var hlg = bg.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = BpgTheme.Px(5);
            hlg.padding = new RectOffset(
                Mathf.RoundToInt(BpgTheme.Px(12)), Mathf.RoundToInt(BpgTheme.Px(14)),
                Mathf.RoundToInt(BpgTheme.Px(9)), Mathf.RoundToInt(BpgTheme.Px(9)));
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;
            var csf = bg.gameObject.AddComponent<ContentSizeFitter>();
            csf.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var chevRt = UIFactory.CreateRect("Chevron", bg.transform);
            BpgUiKit.SetPreferredSize(chevRt, BpgTheme.Px(14), BpgTheme.Px(14));
            var chevImg = chevRt.gameObject.AddComponent<Image>();
            chevImg.sprite = BpgSprites.BackChevronIcon();
            chevImg.color = BpgTheme.TextPrimary;
            chevImg.raycastTarget = false;

            BpgUiKit.CreateLabel("Lbl", bg.transform, label, 12.5f, BpgTheme.TextPrimary, true);
        }

        private static void PlaceMapText(Transform parent, string text, float xFigma, float yFigma)
        {
            var lbl = BpgUiKit.CreateLabel("MapLbl_" + text, parent, text, 9f, BpgTheme.Hex("#6E7EA8", 0.55f), false, TextAlignmentOptions.Left, 2.0f);
            lbl.rectTransform.anchorMin = lbl.rectTransform.anchorMax = new Vector2(0f, 1f);
            lbl.rectTransform.pivot = new Vector2(0f, 1f);
            lbl.rectTransform.anchoredPosition = new Vector2(BpgTheme.Px(xFigma), -BpgTheme.Px(yFigma));
            lbl.rectTransform.sizeDelta = new Vector2(BpgTheme.Px(180f), BpgTheme.Px(16f));
        }

        private static void BuildDashedLine(Transform parent, Vector2 fromFigma, Vector2 toFigma, Color color)
        {
            Vector2 delta = toFigma - fromFigma;
            float dist = delta.magnitude;
            int segments = Mathf.Max(4, Mathf.FloorToInt(dist / 11f));
            float angleDeg = Mathf.Atan2(-delta.y, delta.x) * Mathf.Rad2Deg;

            for (int i = 0; i < segments; i++)
            {
                float t = (i + 0.5f) / segments;
                Vector2 pos = Vector2.Lerp(fromFigma, toFigma, t);
                var dash = UIFactory.CreateRect($"LockDash_{i}", parent);
                dash.anchorMin = dash.anchorMax = new Vector2(0f, 1f);
                dash.pivot = new Vector2(0.5f, 0.5f);
                dash.anchoredPosition = new Vector2(BpgTheme.Px(pos.x), -BpgTheme.Px(pos.y));
                dash.sizeDelta = new Vector2(BpgTheme.Px(5.5f), BpgTheme.Px(2f));
                dash.localRotation = Quaternion.Euler(0f, 0f, angleDeg);
                var img = dash.gameObject.AddComponent<Image>();
                img.color = color;
                img.raycastTarget = false;
            }
        }
    }
}
