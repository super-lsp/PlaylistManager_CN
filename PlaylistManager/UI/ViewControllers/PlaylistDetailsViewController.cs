using BeatSaberMarkupLanguage;
using BeatSaberMarkupLanguage.Attributes;
using BeatSaberMarkupLanguage.Components;
using BeatSaberMarkupLanguage.Parser;
using BeatSaberPlaylistsLib.Blist;
using BeatSaberPlaylistsLib.Legacy;
using BeatSaberPlaylistsLib.Types;
using HMUI;
using PlaylistManager.Interfaces;
using PlaylistManager.Utilities;
using System;
using System.ComponentModel;
using System.IO;
using IPA.Loader;
using SiraUtil.Zenject;
using UnityEngine;
using Zenject;

namespace PlaylistManager.UI
{
    public class PlaylistDetailsViewController : IInitializable, IDisposable, ILevelCollectionUpdater, INotifyPropertyChanged
    {
        private readonly LevelPackDetailViewController levelPackDetailViewController;
        private readonly ImageSelectionModalController imageSelectionModalController;
        private readonly PopupModalsController popupModalsController;
        private readonly PluginMetadata pluginMetadata;
        private readonly BSMLParser bsmlParser;

        private bool parsed;
        private IPlaylist selectedPlaylist;
        private BeatSaberPlaylistsLib.PlaylistManager parentManager;
        public event PropertyChangedEventHandler PropertyChanged;

        [UIComponent("modal")]
        private readonly RectTransform modalTransform;

        private Vector3 modalPosition;

        [UIComponent("name-setting")]
        private RectTransform nameSettingTransform;

        [UIComponent("author-setting")]
        private RectTransform authorSettingTransform;

        [UIComponent("playlist-cover")]
        private readonly ClickableImage playlistCoverView;

        [UIComponent("text-page")]
        private TextPageScrollView descriptionTextPage;

        [UIParams]
        private readonly BSMLParserParams parserParams;

        public PlaylistDetailsViewController(LevelPackDetailViewController levelPackDetailViewController, ImageSelectionModalController imageSelectionModalController,
            PopupModalsController popupModalsController, UBinder<Plugin, PluginMetadata> pluginMetadata, BSMLParser bsmlParser)
        {
            this.levelPackDetailViewController = levelPackDetailViewController;
            this.imageSelectionModalController = imageSelectionModalController;
            this.popupModalsController = popupModalsController;
            this.pluginMetadata = pluginMetadata.Value;
            this.bsmlParser = bsmlParser;
            parsed = false;
        }

        public void Initialize()
        {
            imageSelectionModalController.ImageSelectedEvent += ImageSelectionModalController_ImageSelectedEvent;
        }

        public void Dispose()
        {
            imageSelectionModalController.ImageSelectedEvent -= ImageSelectionModalController_ImageSelectedEvent;

            if (selectedPlaylist != null)
            {
                selectedPlaylist.SpriteLoaded -= SelectedPlaylist_SpriteLoaded;
            }
        }

        private void Parse()
        {
            if (!parsed)
            {
                bsmlParser.Parse(BeatSaberMarkupLanguage.Utilities.GetResourceContent(pluginMetadata.Assembly, "PlaylistManager.UI.Views.PlaylistDetailsView.bsml"), levelPackDetailViewController._detailWrapper.gameObject, this);
                modalPosition = modalTransform.position;
            }
            modalTransform.position = modalPosition;
        }

        [UIAction("#post-parse")]
        private void PostParse()
        {
            parsed = true;

            var nameKeyboardModal = nameSettingTransform.Find("BSMLModalKeyboard").GetComponent<ModalView>();
            nameKeyboardModal._animateParentCanvas = false;

            var authorKeyboardModal = authorSettingTransform.Find("BSMLModalKeyboard").GetComponent<ModalView>();
            authorKeyboardModal._animateParentCanvas = false;
        }

        internal void ShowDetails()
        {
            Parse();
            parserParams.EmitEvent("close-modal");
            parserParams.EmitEvent("open-modal");

            // Update values
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(PlaylistName)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(NameHint)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(PlaylistAuthor)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(AuthorHint)));
            UpdateReadOnly();
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(PlaylistAllowDuplicates)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(PlaylistDescription)));
            playlistCoverView.sprite = selectedPlaylist.Sprite;
            descriptionTextPage.ScrollTo(0, true);
        }

        #region Name, Author, Description

        // Methods

        [UIAction("string-formatter")]
        private string StringFormatter(string inputString)
        {
            if (inputString.Length > 15)
            {
                return inputString.Substring(0, 15) + "...";
            }
            return inputString;
        }

        // Values

        [UIValue("playlist-name")]
        private string PlaylistName
        {
            get => selectedPlaylist == null ? " " : selectedPlaylist.Title;
            set
            {
                selectedPlaylist.Title = value;
                if (!selectedPlaylist.HasCover)
                {
                    selectedPlaylist.SpriteLoaded += SelectedPlaylist_SpriteLoaded;
                    selectedPlaylist.RaiseCoverImageChangedForDefaultCover();
                }
                selectedPlaylist.RaisePlaylistChanged();
                parentManager.StorePlaylist((IPlaylist)selectedPlaylist);
                Events.RaisePlaylistRenamed((IPlaylist)selectedPlaylist, parentManager);
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(PlaylistName)));
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(NameHint)));
            }
        }

        [UIValue("name-hint")]
        private string NameHint
        {
            get => string.IsNullOrWhiteSpace(PlaylistName) ? " " : PlaylistName;
        }

        [UIValue("playlist-author")]
        private string PlaylistAuthor
        {
            get => selectedPlaylist == null || selectedPlaylist.Author == null ? " " : selectedPlaylist.Author;
            set
            {
                selectedPlaylist.Author = value;
                selectedPlaylist.RaisePlaylistChanged();
                parentManager.StorePlaylist((IPlaylist)selectedPlaylist);
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(PlaylistAuthor)));
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(AuthorHint)));
            }
        }

        [UIValue("author-hint")]
        private string AuthorHint
        {
            get => string.IsNullOrWhiteSpace(PlaylistAuthor) ? " " : PlaylistAuthor;
        }

        [UIValue("playlist-description")]
        private string PlaylistDescription
        {
            get => selectedPlaylist == null || selectedPlaylist.Description == null ? "" : selectedPlaylist.Description;
        }

        #endregion

        #region Read Only

        // Methods

        [UIAction("read-only-toggled")]
        private void ReadOnlyToggled(bool playlistReadOnly)
        {
            if (playlistReadOnly)
            {
                PlaylistReadOnly = true;
            }
            else if (PlaylistReadOnly != playlistReadOnly)
            {
                popupModalsController.ShowYesNoModal(modalTransform, "关闭只读会将此歌单复制一份，并在副本上启用写入。是否继续？", ClonePlaylist, noButtonPressedCallback: UpdateReadOnly, animateParentCanvas: false);
            }
        }

        private void ClonePlaylist()
        {
            var playlistPath = Path.Combine(parentManager.PlaylistPath, $"{selectedPlaylist.Filename}.{selectedPlaylist.SuggestedExtension}");
            if (File.Exists(playlistPath))
            {
                var clonedPlaylist = BeatSaberPlaylistsLib.PlaylistManager.DefaultManager.DefaultHandler?.Deserialize(File.OpenRead(playlistPath));
                clonedPlaylist.ReadOnly = false;
                selectedPlaylist.RaisePlaylistChanged();
                parentManager.StorePlaylist(clonedPlaylist);
                PlaylistLibUtils.playlistManager.RequestRefresh("歌单管理器（插件）");
                popupModalsController.ShowOkModal(modalTransform, "歌单已复制！", null, animateParentCanvas: false);
            }
            else
            {
                popupModalsController.ShowOkModal(modalTransform, "复制歌单时出错，请稍后重试。", null, animateParentCanvas: false);
            }
            UpdateReadOnly();
        }

        private void UpdateReadOnly()
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(PlaylistReadOnly)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ReadOnlyVisible)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Editable)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CoverHint)));
        }

        // Values

        [UIValue("playlist-read-only")]
        private bool PlaylistReadOnly
        {
            get => selectedPlaylist == null ? false : selectedPlaylist.ReadOnly;
            set
            {
                selectedPlaylist.ReadOnly = value;
                selectedPlaylist.RaisePlaylistChanged();
                parentManager.StorePlaylist((IPlaylist)selectedPlaylist);
                UpdateReadOnly();
            }
        }

        [UIValue("read-only-visible")]
        private bool ReadOnlyVisible => PlaylistReadOnly;

        [UIValue("editable")]
        private bool Editable => !PlaylistReadOnly;

        #endregion

        #region Allow Duplicates

        // Methods

        [UIAction("duplicates-toggled")]
        private void DuplicatesToggled(bool playlistAllowDuplicates)
        {
            if (playlistAllowDuplicates)
            {
                PlaylistAllowDuplicates = true;
            }
            else if (PlaylistAllowDuplicates != playlistAllowDuplicates)
            {
                popupModalsController.ShowYesNoModal(modalTransform, "确定要关闭此歌单的允许重复吗？此操作会同时删除歌单中的所有重复歌曲。", DeleteDuplicates, noButtonPressedCallback: DontDeleteDuplicates, animateParentCanvas: false);
            }
        }

        private void DeleteDuplicates() => PlaylistAllowDuplicates = false;

        private void DontDeleteDuplicates() => PlaylistAllowDuplicates = true;

        // Values

        [UIValue("playlist-allow-duplicates")]
        private bool PlaylistAllowDuplicates
        {
            get => selectedPlaylist == null ? false : selectedPlaylist.AllowDuplicates;
            set
            {
                selectedPlaylist.AllowDuplicates = value;

                if (!value)
                {
                    if (selectedPlaylist is BlistPlaylist blistPlaylist)
                    {
                        blistPlaylist.RemoveDuplicates();
                    }
                    else if (selectedPlaylist is LegacyPlaylist legacyPlaylist)
                    {
                        legacyPlaylist.RemoveDuplicates();
                    }
                }

                selectedPlaylist.RaisePlaylistChanged();
                parentManager.StorePlaylist((IPlaylist)selectedPlaylist);
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(PlaylistAllowDuplicates)));
            }

        }

        #endregion

        #region Playlist Cover

        [UIAction("playlist-cover-clicked")]
        private void OpenImageSelectionModal()
        {
            if (!PlaylistReadOnly)
            {
                imageSelectionModalController.ShowModal((IPlaylist)selectedPlaylist);
            }
        }

        private void ImageSelectionModalController_ImageSelectedEvent(byte[] imageBytes)
        {
            selectedPlaylist.SpriteLoaded += SelectedPlaylist_SpriteLoaded;
            try
            {
                selectedPlaylist.SetCover(imageBytes);
                _ = selectedPlaylist.Sprite;
                selectedPlaylist.RaisePlaylistChanged();
                parentManager.StorePlaylist((IPlaylist)selectedPlaylist);
            }
            catch (Exception e)
            {
                popupModalsController.ShowOkModal(modalTransform, "加载图片出错，请查看日志了解详情。", null, animateParentCanvas: false);
                Plugin.Log.Critical(e.Message);
            }
        }

        private void SelectedPlaylist_SpriteLoaded(object sender, EventArgs e)
        {
            playlistCoverView.sprite = selectedPlaylist.Sprite;
            selectedPlaylist.SpriteLoaded -= SelectedPlaylist_SpriteLoaded;
        }

        [UIValue("cover-hint")]
        private string CoverHint => PlaylistReadOnly ? "封面图片" : "设置封面";

        #endregion

        public void LevelCollectionUpdated(BeatmapLevelPack annotatedBeatmapLevelCollection, BeatSaberPlaylistsLib.PlaylistManager parentManager)
        {
            if (selectedPlaylist != null)
            {
                selectedPlaylist.SpriteLoaded -= SelectedPlaylist_SpriteLoaded;
            }

            if (annotatedBeatmapLevelCollection is PlaylistLevelPack playlistLevelPack)
            {
                selectedPlaylist = playlistLevelPack.playlist;
                this.parentManager = parentManager;
            }
            else
            {
                selectedPlaylist = null;
                this.parentManager = null;
            }
        }
    }
}
