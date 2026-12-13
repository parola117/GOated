using System;
using System.Collections.Generic;
using BeachPleaseGo.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BeachPleaseGo.UI
{
    public class BpgArtistProfile
    {
        public string Id;
        public string DisplayName;
        public string Subtitle;
        public string RarityTag;
        public string LocationTag;
        public string[] Genres;
        public string Bio;
        public string TrackTitle;
        public string Listeners;
        public string Collectors;
        public string RarityPercent;
        public string PortraitResource;
        public Sprite CustomPortrait;
        public int XpReward;

        public static BpgArtistProfile FromArtistData(ArtistData artist, int xpOverride = -1)
        {
            if (artist == null) return TravisScott;
            string id = (artist.id ?? "").ToLowerInvariant();
            BpgArtistProfile preset;
            if (id.Contains("travis")) preset = TravisScott;
            else if (id.Contains("irina")) preset = IrinaRimes;
            else if (id.Contains("alterno")) preset = Alternosfera;
            else if (id.Contains("albert")) preset = AlbertNbn;
            else
            {
                preset = new BpgArtistProfile
                {
                    Id = artist.id,
                    DisplayName = string.IsNullOrEmpty(artist.displayName) ? "MYSTERY ARTIST" : artist.displayName.ToUpperInvariant(),
                    Subtitle = "Beach, Please! Live Act\nRomania",
                    RarityTag = artist.isSecret ? "Secret · Rare" : "Festival · #01",
                    LocationTag = "MAIN STAGE",
                    Genres = new[] { "Festival", "Live Act", "Beach Please" },
                    Bio = $"{artist.displayName} unlocked via AR stage capture at Beach, Please! Go.",
                    TrackTitle = "Live Preview",
                    Listeners = "1.5M",
                    Collectors = "850",
                    RarityPercent = "TOP 5%",
                    PortraitResource = "Artist_TravisScott",
                    CustomPortrait = artist.portrait,
                    XpReward = artist.xpReward > 0 ? artist.xpReward : 250,
                };
            }

            if (artist.portrait != null) preset.CustomPortrait = artist.portrait;
            if (xpOverride > 0) preset.XpReward = xpOverride;
            else if (artist.xpReward > 0 && id != "travis_scott") preset.XpReward = artist.xpReward;
            return preset;
        }

        public static BpgArtistProfile TravisScott => new BpgArtistProfile
        {
            Id = "travis_scott",
            DisplayName = "TRAVIS SCOTT",
            Subtitle = "Rapper\nUSA",
            RarityTag = "Epic · #03",
            LocationTag = "ARENELE ROMANE",
            Genres = new[] { "Dream Pop", "Analog Synth", "Visual Art" },
            Bio = "Travis Scott is an American rapper, producer, and cultural icon known for psychedelic trap production, autotuned vocals, and explosive performances.",
            TrackTitle = "FE!N",
            Listeners = "68M",
            Collectors = "1,240",
            RarityPercent = "TOP 3%",
            PortraitResource = "Artist_TravisScott",
            XpReward = 250,
        };

        public static BpgArtistProfile IrinaRimes => new BpgArtistProfile
        {
            Id = "irina_rimes",
            DisplayName = "IRINA RIMES",
            Subtitle = "Pop Vocalist · Songwriter\nRomania",
            RarityTag = "Common · #07",
            LocationTag = "ARTS DISTRICT",
            Genres = new[] { "Pop", "Indie Pop", "Live Vocals" },
            Bio = "Moldovan-Romanian singer and songwriter celebrated for haunting melodies, heartfelt lyrics, and magnetic festival live sets.",
            TrackTitle = "Visele (Live)",
            Listeners = "1.2M",
            Collectors = "3,410",
            RarityPercent = "TOP 22%",
            PortraitResource = "Artist_IrinaRimes",
            XpReward = 150,
        };

        public static BpgArtistProfile Alternosfera => new BpgArtistProfile
        {
            Id = "alternosfera",
            DisplayName = "ALTERNOSFERA",
            Subtitle = "Alternative Rock Band\nChișinău",
            RarityTag = "Rare · #12",
            LocationTag = "SOHO PLAZA",
            Genres = new[] { "Rock", "Alternative", "Live Band" },
            Bio = "Iconic Eastern European alternative rock band blending heavy guitar riffs, poetic songwriting, and high-voltage stage energy.",
            TrackTitle = "Wamintirile",
            Listeners = "420K",
            Collectors = "1,890",
            RarityPercent = "TOP 11%",
            PortraitResource = "Artist_Alternosfera",
            XpReward = 200,
        };

        public static BpgArtistProfile AlbertNbn => new BpgArtistProfile
        {
            Id = "albert_nbn",
            DisplayName = "ALBERT NBN",
            Subtitle = "Trap & Rap Artist\nRomania",
            RarityTag = "Common · #14",
            LocationTag = "GALLERY ROW",
            Genres = new[] { "Rap", "Trap", "Festival" },
            Bio = "Rising Romanian trap voice bringing raw street energy, punchy 808 anthems, and massive moshpit moments to Beach, Please!",
            TrackTitle = "Moshpit Anthem",
            Listeners = "640K",
            Collectors = "2,150",
            RarityPercent = "TOP 18%",
            PortraitResource = "Artist_AlbertNbn",
            XpReward = 150,
        };
    }

    /// <summary>
    /// Screen 04 — Artist Revealed! Collectible Card Overlay.
    /// Matches the finalized Figma design pixel-for-pixel and is reused both from Catalogue
    /// and as the live victory reveal after completing the AR scan + CatchFlowQuiz!
    /// </summary>
    public class BpgArtistRevealOverlay
    {
        public readonly RectTransform Root;

        private readonly Image _photoImage;
        private readonly AspectRatioFitter _photoFitter;
        private readonly TextMeshProUGUI _rarityText;
        private readonly TextMeshProUGUI _locationText;
        private readonly TextMeshProUGUI _xpText;
        private readonly TextMeshProUGUI _artistNameText;
        private readonly TextMeshProUGUI _subtitleText;
        private readonly Transform _genresRow;
        private readonly TextMeshProUGUI _bioText;
        private readonly TextMeshProUGUI _listenersVal;
        private readonly TextMeshProUGUI _collectorsVal;
        private readonly TextMeshProUGUI _rarityVal;
        private readonly TextMeshProUGUI _collectBtnLabel;
        private readonly TextMeshProUGUI _shareBtnLabel;
        private readonly Image _shareBtnBg;
        private readonly Image _shareBtnBorder;
        private readonly BpgTrackEqualizer _equalizer;

        private Action _onCollect;
        private Action _onKeepExploring;
        private bool _shareCopied;
        private BpgArtistProfile _current;

        public BpgArtistRevealOverlay(Transform parent)
        {
            Root = UIFactory.CreateRect("Screen04_ArtistRevealed", parent);
            UIFactory.Stretch(Root);

            // Frosted dark backdrop over map / AR camera
            var backdrop = UIFactory.CreateImage("Backdrop", Root, BpgTheme.OverlayBackdrop);
            UIFactory.Stretch(backdrop.rectTransform);

            // Scroll-safe vertical wrapper so shorter phones never clip buttons
            var wrapper = UIFactory.CreateRect("ContentWrapper", Root);
            UIFactory.Stretch(wrapper, BpgTheme.Px(18), BpgTheme.Px(18), BpgTheme.Px(14), BpgTheme.Px(18));
            var vlg = wrapper.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = BpgTheme.Px(12);
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            // 1. Top Celebratory Discovery Banner ("• NEW ARTIST REVEALED" + "+250 XP")
            var bannerRow = UIFactory.CreateRect("CelebrationBanner", wrapper);
            var bannerHlg = bannerRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            bannerHlg.spacing = BpgTheme.Px(8);
            bannerHlg.childAlignment = TextAnchor.MiddleCenter;
            bannerHlg.childControlWidth = true;
            bannerHlg.childControlHeight = true;
            bannerHlg.childForceExpandWidth = false;
            bannerHlg.childForceExpandHeight = false;
            BpgUiKit.SetPreferredSize(bannerRow, -1f, BpgTheme.Px(30));

            BpgUiKit.CreateBadgePill("NewPill", bannerRow, "NEW ARTIST REVEALED", BpgTheme.BpLime, BpgTheme.WithAlpha(BpgTheme.BpGreen, 0.16f), true, 10f);
            var xpPill = BpgUiKit.CreateBadgePill("XpPill", bannerRow, "+250 XP", BpgTheme.BpChartreuse, BpgTheme.WithAlpha(BpgTheme.BpChartreuse, 0.16f), false, 10f);
            _xpText = xpPill.GetComponentInChildren<TextMeshProUGUI>();

            // 2. Scroll-safe middle container holding Collectible Hero Artist Reveal Card
            var scrollRt = UIFactory.CreateRect("CardScrollArea", wrapper);
            var scLe = scrollRt.gameObject.AddComponent<LayoutElement>();
            scLe.flexibleHeight = 1f;
            scrollRt.gameObject.AddComponent<Image>().color = Color.clear;
            scrollRt.gameObject.AddComponent<RectMask2D>();

            var sr = scrollRt.gameObject.AddComponent<ScrollRect>();
            sr.horizontal = false;
            sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Elastic;
            sr.viewport = scrollRt;

            var scrollContent = UIFactory.CreateRect("CardScrollContent", scrollRt);
            scrollContent.anchorMin = new Vector2(0f, 1f);
            scrollContent.anchorMax = new Vector2(1f, 1f);
            scrollContent.pivot = new Vector2(0.5f, 1f);
            scrollContent.offsetMin = Vector2.zero;
            scrollContent.offsetMax = Vector2.zero;
            sr.content = scrollContent;

            var scVlg = scrollContent.gameObject.AddComponent<VerticalLayoutGroup>();
            scVlg.childControlWidth = true;
            scVlg.childControlHeight = true;
            scVlg.childForceExpandWidth = true;
            scVlg.childForceExpandHeight = false;
            var scCsf = scrollContent.gameObject.AddComponent<ContentSizeFitter>();
            scCsf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var card = BpgUiKit.CreateRoundedBox("ArtistRevealCard", scrollContent, BpgTheme.SurfaceBase, 28, BpgTheme.BorderPurple, 1.5f, false);
            var cardVlg = card.gameObject.AddComponent<VerticalLayoutGroup>();
            cardVlg.spacing = 0f;
            cardVlg.childAlignment = TextAnchor.UpperCenter;
            cardVlg.childControlWidth = true;
            cardVlg.childControlHeight = true;
            cardVlg.childForceExpandWidth = true;
            cardVlg.childForceExpandHeight = false;

            // 2a. Hero Artist Photo Container (rounded top corners, bottom gradient fade)
            var heroContainer = UIFactory.CreateRect("ArtistArtworkHero", card.transform);
            BpgUiKit.SetPreferredSize(heroContainer, -1f, BpgTheme.Px(236));
            var heroMaskBg = heroContainer.gameObject.AddComponent<Image>();
            heroMaskBg.sprite = BpgSprites.RoundedRect(Mathf.RoundToInt(BpgTheme.Px(26)));
            heroMaskBg.type = Image.Type.Sliced;
            heroMaskBg.color = BpgTheme.SurfaceDark;
            var heroMask = heroContainer.gameObject.AddComponent<Mask>();
            heroMask.showMaskGraphic = true;

            var photoRt = UIFactory.CreateRect("ArtistArtworkPhoto", heroContainer);
            UIFactory.Stretch(photoRt);
            _photoImage = photoRt.gameObject.AddComponent<Image>();
            _photoImage.raycastTarget = false;
            _photoFitter = photoRt.gameObject.AddComponent<AspectRatioFitter>();
            _photoFitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            _photoFitter.aspectRatio = 1.46f;

            // Bottom gradient fade into card surface
            var fadeRt = UIFactory.CreateRect("BottomFade", heroContainer);
            fadeRt.anchorMin = new Vector2(0f, 0f);
            fadeRt.anchorMax = new Vector2(1f, 0.44f);
            fadeRt.offsetMin = Vector2.zero;
            fadeRt.offsetMax = Vector2.zero;
            var fadeImg = fadeRt.gameObject.AddComponent<Image>();
            fadeImg.sprite = BpgSprites.VerticalGradient(BpgTheme.WithAlpha(BpgTheme.SurfaceBase, 0f), BpgTheme.SurfaceBase, "card_hero_fade");
            fadeImg.raycastTarget = false;

            // Floating badges top-left ("• Epic · #03") & top-right ("• ARENELE ROMANE")
            var rarityPill = BpgUiKit.CreateBadgePill("RarityPill", heroContainer, "Epic · #03", BpgTheme.SubPurpleSoft, BpgTheme.Hex("#0D1024", 0.86f), true, 10f);
            rarityPill.anchorMin = rarityPill.anchorMax = new Vector2(0f, 1f);
            rarityPill.pivot = new Vector2(0f, 1f);
            rarityPill.anchoredPosition = new Vector2(BpgTheme.Px(14), -BpgTheme.Px(14));
            _rarityText = rarityPill.GetComponentInChildren<TextMeshProUGUI>();

            var locPill = BpgUiKit.CreateBadgePill("LocationPill", heroContainer, "ARENELE ROMANE", BpgTheme.BpLime, BpgTheme.SurfaceGlassStrong, true, 9.5f);
            locPill.anchorMin = locPill.anchorMax = new Vector2(1f, 1f);
            locPill.pivot = new Vector2(1f, 1f);
            locPill.anchoredPosition = new Vector2(-BpgTheme.Px(14), -BpgTheme.Px(14));
            _locationText = locPill.GetComponentInChildren<TextMeshProUGUI>();
            if (_locationText != null) _locationText.color = BpgTheme.TextPrimary;

            // 2b. Card Profile Body
            var body = UIFactory.CreateRect("ArtistProfileBody", card.transform);
            var bodyVlg = body.gameObject.AddComponent<VerticalLayoutGroup>();
            bodyVlg.spacing = BpgTheme.Px(10);
            bodyVlg.padding = new RectOffset(
                Mathf.RoundToInt(BpgTheme.Px(18)), Mathf.RoundToInt(BpgTheme.Px(18)),
                Mathf.RoundToInt(BpgTheme.Px(8)), Mathf.RoundToInt(BpgTheme.Px(16)));
            bodyVlg.childAlignment = TextAnchor.UpperLeft;
            bodyVlg.childControlWidth = true;
            bodyVlg.childControlHeight = true;
            bodyVlg.childForceExpandWidth = true;
            bodyVlg.childForceExpandHeight = false;

            // Name + Verified badge row
            var nameBlock = UIFactory.CreateRect("NameBlock", body);
            var nbVlg = nameBlock.gameObject.AddComponent<VerticalLayoutGroup>();
            nbVlg.spacing = BpgTheme.Px(3);
            nbVlg.childControlWidth = true;
            nbVlg.childControlHeight = true;
            nbVlg.childForceExpandWidth = true;
            nbVlg.childForceExpandHeight = false;

            var nameRow = UIFactory.CreateRect("NameRow", nameBlock);
            var nrHlg = nameRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            nrHlg.spacing = BpgTheme.Px(8);
            nrHlg.childAlignment = TextAnchor.MiddleLeft;
            nrHlg.childControlWidth = true;
            nrHlg.childControlHeight = true;
            nrHlg.childForceExpandWidth = false;
            nrHlg.childForceExpandHeight = false;

            _artistNameText = BpgUiKit.CreateLabel("ArtistName", nameRow, "TRAVIS SCOTT", 24f, BpgTheme.TextPrimary, true, TextAlignmentOptions.Left, 0.5f);
            var verRt = UIFactory.CreateRect("Verified", nameRow);
            BpgUiKit.SetPreferredSize(verRt, BpgTheme.Px(19), BpgTheme.Px(19));
            var verImg = verRt.gameObject.AddComponent<Image>();
            verImg.sprite = BpgSprites.LoadFigma("Icon_Verified") ?? BpgSprites.Circle();
            verImg.color = Color.white;
            verImg.preserveAspect = true;
            verImg.raycastTarget = false;

            _subtitleText = BpgUiKit.CreateLabel("Subtitle", nameBlock, "Rapper\nUSA", 12f, BpgTheme.SubPurpleSoft, false, TextAlignmentOptions.Left, 0f, true);

            // Genre chips row
            var genresGo = UIFactory.CreateRect("GenresRow", body);
            var gHlg = genresGo.gameObject.AddComponent<HorizontalLayoutGroup>();
            gHlg.spacing = BpgTheme.Px(7);
            gHlg.childAlignment = TextAnchor.MiddleLeft;
            gHlg.childControlWidth = true;
            gHlg.childControlHeight = true;
            gHlg.childForceExpandWidth = false;
            gHlg.childForceExpandHeight = false;
            _genresRow = genresGo;

            // Bio paragraph
            _bioText = BpgUiKit.CreateLabel("Bio", body, "", 12.5f, BpgTheme.TextSecondary, false, TextAlignmentOptions.Left, 0f, true);
            _bioText.lineSpacing = 8f;

            // 2c. Live Interactive FE!N Track Preview Equalizer
            _equalizer = BuildTrackPlayer(body);

            // Divider line
            var div = UIFactory.CreateImage("Divider", body, BpgTheme.WithAlpha(BpgTheme.BorderSubtle, 0.8f));
            BpgUiKit.SetPreferredSize(div.rectTransform, -1f, BpgTheme.Px(1));

            // 2d. Collector Stats Strip (68M · 1,240 · TOP 3%)
            var statsRow = UIFactory.CreateRect("StatsRow", body);
            var sHlg = statsRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            sHlg.childAlignment = TextAnchor.MiddleCenter;
            sHlg.childControlWidth = true;
            sHlg.childControlHeight = true;
            sHlg.childForceExpandWidth = true;
            sHlg.childForceExpandHeight = false;
            BpgUiKit.SetPreferredSize(statsRow, -1f, BpgTheme.Px(38));

            _listenersVal = BuildStatColumn(statsRow, "68M", "LISTENERS", BpgTheme.TextPrimary);
            _collectorsVal = BuildStatColumn(statsRow, "1,240", "COLLECTORS", BpgTheme.SubBlueSoft);
            _rarityVal = BuildStatColumn(statsRow, "TOP 3%", "RARITY", BpgTheme.BpChartreuse);

            // 3. Bottom Action Dock (Primary Acid-Lime Collect CTA + Share Find / Keep Exploring)
            var dock = UIFactory.CreateRect("RevealActionDock", wrapper);
            var dVlg = dock.gameObject.AddComponent<VerticalLayoutGroup>();
            dVlg.spacing = BpgTheme.Px(10);
            dVlg.childControlWidth = true;
            dVlg.childControlHeight = true;
            dVlg.childForceExpandWidth = true;
            dVlg.childForceExpandHeight = false;

            BpgUiKit.CreatePillButton(
                "CollectCta", dock, "Collect Artist to Catalogue", 52f,
                BpgTheme.BpLime, BpgTheme.TextInverse, BpgTheme.WithAlpha(BpgTheme.BpChartreuse, 0.35f),
                () =>
                {
                    _equalizer.StopPlayback();
                    _onCollect?.Invoke();
                },
                out _collectBtnLabel, out _, 15f, true);

            var secRow = UIFactory.CreateRect("SecondaryRow", dock);
            var secHlg = secRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            secHlg.spacing = BpgTheme.Px(10);
            secHlg.childControlWidth = true;
            secHlg.childControlHeight = true;
            secHlg.childForceExpandWidth = true;
            secHlg.childForceExpandHeight = false;

            BpgUiKit.CreatePillButton(
                "ShareBtn", secRow, "Share Find", 48f,
                BpgTheme.Hex("#161D33"), BpgTheme.TextPrimary, BpgTheme.Hex("#33416B"),
                ToggleShare, out _shareBtnLabel, out _shareBtnBg, 13.5f, true);
            _shareBtnBorder = _shareBtnBg.transform.Find("Border")?.GetComponent<Image>();

            BpgUiKit.CreatePillButton(
                "KeepExploringBtn", secRow, "Keep Exploring", 48f,
                BpgTheme.WithAlpha(BpgTheme.SurfaceBase, 0.8f), BpgTheme.TextSecondary, BpgTheme.BorderSubtle,
                () =>
                {
                    _equalizer.StopPlayback();
                    _onKeepExploring?.Invoke();
                },
                out _, out _, 13.5f, true);

            Root.gameObject.SetActive(false);
        }

        public void Show(BpgArtistProfile profile, Action onCollect, Action onKeepExploring, string collectLabel = "Collect Artist to Catalogue")
        {
            _current = profile ?? BpgArtistProfile.TravisScott;
            _onCollect = onCollect;
            _onKeepExploring = onKeepExploring;
            _shareCopied = false;
            ApplyShareStyle();

            var sprite = _current.CustomPortrait != null
                ? _current.CustomPortrait
                : BpgSprites.LoadFigma(_current.PortraitResource);
            _photoImage.sprite = sprite;
            _photoImage.color = sprite != null ? Color.white : BpgTheme.SubPurpleDark;
            if (sprite != null && sprite.rect.height > 0f)
            {
                _photoFitter.aspectRatio = sprite.rect.width / sprite.rect.height;
            }

            if (_rarityText != null) _rarityText.text = _current.RarityTag;
            if (_locationText != null) _locationText.text = _current.LocationTag;
            if (_xpText != null) _xpText.text = $"+{_current.XpReward} XP";
            _artistNameText.text = _current.DisplayName;
            _subtitleText.text = _current.Subtitle;
            _bioText.text = _current.Bio;
            _listenersVal.text = _current.Listeners;
            _collectorsVal.text = _current.Collectors;
            _rarityVal.text = _current.RarityPercent;
            _collectBtnLabel.text = collectLabel;

            for (int i = _genresRow.childCount - 1; i >= 0; i--)
            {
                UnityEngine.Object.Destroy(_genresRow.GetChild(i).gameObject);
            }
            if (_current.Genres != null)
            {
                foreach (var g in _current.Genres)
                {
                    BpgUiKit.CreateTagChip("Genre_" + g, _genresRow, g);
                }
            }

            _equalizer.StopPlayback();
            _equalizer.SetTrackTitle(_current.TrackTitle);
            Root.gameObject.SetActive(true);
        }

        public void Hide()
        {
            _equalizer.StopPlayback();
            Root.gameObject.SetActive(false);
        }

        private void ToggleShare()
        {
            _shareCopied = !_shareCopied;
            if (_shareCopied && _current != null)
            {
                GUIUtility.systemCopyBuffer = $"Just discovered {_current.DisplayName} at #BeachPleaseGO!";
            }
            ApplyShareStyle();
        }

        private void ApplyShareStyle()
        {
            if (_shareBtnBg == null) return;
            _shareBtnBg.color = _shareCopied ? BpgTheme.BpOliveDark : BpgTheme.Hex("#161D33");
            if (_shareBtnBorder != null) _shareBtnBorder.color = _shareCopied ? BpgTheme.WithAlpha(BpgTheme.BpLime, 0.85f) : BpgTheme.Hex("#33416B");
            _shareBtnLabel.color = _shareCopied ? BpgTheme.BpLime : BpgTheme.TextPrimary;
            _shareBtnLabel.text = _shareCopied ? "Link Copied" : "Share Find";
        }

        private BpgTrackEqualizer BuildTrackPlayer(Transform parent)
        {
            var box = BpgUiKit.CreateRoundedBox("TrackPreviewPlayer", parent, BpgTheme.SurfaceDark, 14, BpgTheme.BorderSubtle, 1f, true);
            var borderImg = box.transform.Find("Border")?.GetComponent<Image>();
            BpgUiKit.SetPreferredSize(box.rectTransform, -1f, BpgTheme.Px(64));

            var hlg = box.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = BpgTheme.Px(12);
            hlg.padding = new RectOffset(
                Mathf.RoundToInt(BpgTheme.Px(10)), Mathf.RoundToInt(BpgTheme.Px(14)),
                Mathf.RoundToInt(BpgTheme.Px(9)), Mathf.RoundToInt(BpgTheme.Px(9)));
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            // Play/Pause Circle + Beat Pulse Ring
            var playWrap = UIFactory.CreateRect("PlayButtonWrap", box.transform);
            BpgUiKit.SetPreferredSize(playWrap, BpgTheme.Px(42), BpgTheme.Px(42));

            var pulseRt = UIFactory.CreateRect("PlayPulseRing", playWrap);
            pulseRt.anchorMin = pulseRt.anchorMax = new Vector2(0.5f, 0.5f);
            pulseRt.sizeDelta = new Vector2(BpgTheme.Px(42), BpgTheme.Px(42));
            var pulseImg = pulseRt.gameObject.AddComponent<Image>();
            pulseImg.sprite = BpgSprites.CircleRing(4, false, 16, 128);
            pulseImg.color = Color.clear;
            pulseImg.raycastTarget = false;

            var playCircle = BpgUiKit.CreateCircle("PlayCircle", playWrap, 36f, BpgTheme.BpGreen);
            playCircle.rectTransform.anchorMin = playCircle.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            playCircle.rectTransform.anchoredPosition = Vector2.zero;

            var glyphRt = UIFactory.CreateRect("Glyph", playCircle.transform);
            glyphRt.anchorMin = glyphRt.anchorMax = new Vector2(0.5f, 0.5f);
            glyphRt.sizeDelta = new Vector2(BpgTheme.Px(16), BpgTheme.Px(16));
            var glyphImg = glyphRt.gameObject.AddComponent<Image>();
            glyphImg.sprite = BpgSprites.PlayIcon();
            glyphImg.color = BpgTheme.TextInverse;
            glyphImg.preserveAspect = true;
            glyphImg.raycastTarget = false;

            // Right Info + 28 Dancing Equalizer Bars + Scrubber
            var rightCol = UIFactory.CreateRect("TrackInfoCol", box.transform);
            BpgUiKit.SetFlexibleWidth(rightCol, 1f);
            var rVlg = rightCol.gameObject.AddComponent<VerticalLayoutGroup>();
            rVlg.spacing = BpgTheme.Px(5);
            rVlg.childControlWidth = true;
            rVlg.childControlHeight = true;
            rVlg.childForceExpandWidth = true;
            rVlg.childForceExpandHeight = false;

            var hdr = UIFactory.CreateRect("TrackHeader", rightCol);
            var hdrHlg = hdr.gameObject.AddComponent<HorizontalLayoutGroup>();
            hdrHlg.childAlignment = TextAnchor.MiddleLeft;
            hdrHlg.childControlWidth = true;
            hdrHlg.childControlHeight = true;
            hdrHlg.childForceExpandWidth = false;
            hdrHlg.childForceExpandHeight = false;

            var titleTmp = BpgUiKit.CreateLabel("TrackTitle", hdr, "FE!N", 12f, BpgTheme.TextPrimary, true, TextAlignmentOptions.Left);
            BpgUiKit.SetFlexibleWidth(titleTmp.rectTransform, 1f);
            var timeTmp = BpgUiKit.CreateLabel("TrackTime", hdr, "0:42", 10f, BpgTheme.TextMuted, false, TextAlignmentOptions.Right, 0.4f);

            // 28 Equalizer Bars container
            var eqRow = UIFactory.CreateRect("EqualizerBars", rightCol);
            BpgUiKit.SetPreferredSize(eqRow, -1f, BpgTheme.Px(18));
            var eqHlg = eqRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            eqHlg.spacing = BpgTheme.Px(4.2f);
            eqHlg.childAlignment = TextAnchor.MiddleLeft;
            eqHlg.childControlWidth = false;
            eqHlg.childControlHeight = false;
            eqHlg.childForceExpandWidth = false;
            eqHlg.childForceExpandHeight = false;

            var bars = new List<RectTransform>(28);
            var barImgs = new List<Image>(28);
            var barSprite = BpgSprites.RoundedRect(4);
            float barW = BpgTheme.Px(4f);
            float barMinH = BpgTheme.Px(4f);
            float barMaxH = BpgTheme.Px(17f);

            for (int i = 0; i < 28; i++)
            {
                var br = UIFactory.CreateRect($"eq_{i:00}", eqRow);
                br.sizeDelta = new Vector2(barW, barMinH);
                var bImg = br.gameObject.AddComponent<Image>();
                bImg.sprite = barSprite;
                bImg.type = Image.Type.Sliced;
                bImg.color = BpgTheme.EqMuted;
                bImg.raycastTarget = false;
                bars.Add(br);
                barImgs.Add(bImg);
            }

            // Progress Scrubber Rail
            float railW = BpgTheme.Px(236f);
            var rail = BpgUiKit.CreateRoundedBox("ProgressRail", rightCol, BpgTheme.BarTrack, 2, null, 0f, false);
            BpgUiKit.SetPreferredSize(rail.rectTransform, -1f, BpgTheme.Px(3));

            var fillRt = UIFactory.CreateRect("ProgressFill", rail.transform);
            fillRt.anchorMin = new Vector2(0f, 0f);
            fillRt.anchorMax = new Vector2(0f, 1f);
            fillRt.pivot = new Vector2(0f, 0.5f);
            fillRt.anchoredPosition = Vector2.zero;
            fillRt.sizeDelta = new Vector2(0f, 0f);
            var fillImg = fillRt.gameObject.AddComponent<Image>();
            fillImg.sprite = BpgSprites.HorizontalGradient(BpgTheme.SubBlue, BpgTheme.BpLime, "eq_scrubber");
            fillImg.raycastTarget = false;

            var dotRt = UIFactory.CreateRect("PlayheadDot", rail.transform);
            dotRt.anchorMin = dotRt.anchorMax = new Vector2(0f, 0.5f);
            dotRt.sizeDelta = new Vector2(BpgTheme.Px(7), BpgTheme.Px(7));
            var dotImg = dotRt.gameObject.AddComponent<Image>();
            dotImg.sprite = BpgSprites.Circle();
            dotImg.color = Color.clear;
            dotImg.raycastTarget = false;

            var eq = box.gameObject.AddComponent<BpgTrackEqualizer>();
            eq.Configure(
                "FE!N", box, borderImg, playCircle, glyphImg, pulseRt, pulseImg,
                titleTmp, timeTmp, bars, barImgs, barMinH, barMaxH,
                fillRt, dotRt, dotImg, railW);

            var btn = box.gameObject.AddComponent<Button>();
            btn.targetGraphic = box;
            btn.transition = Selectable.Transition.None;
            box.gameObject.AddComponent<BpgPressScale>().PressedScale = 0.98f;
            btn.onClick.AddListener(eq.TogglePlay);

            return eq;
        }

        private static TextMeshProUGUI BuildStatColumn(Transform parent, string val, string label, Color valColor)
        {
            var col = UIFactory.CreateRect("Stat_" + label, parent);
            var vlg = col.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = BpgTheme.Px(2);
            vlg.childAlignment = TextAnchor.MiddleCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var vt = BpgUiKit.CreateLabel("Val", col, val, 14f, valColor, true, TextAlignmentOptions.Center);
            BpgUiKit.CreateLabel("Lbl", col, label, 8.5f, BpgTheme.TextMuted, true, TextAlignmentOptions.Center, 0.6f);
            return vt;
        }
    }
}
