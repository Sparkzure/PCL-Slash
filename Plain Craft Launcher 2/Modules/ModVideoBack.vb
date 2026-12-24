Public Module ModVideoBack

    Private ReadOnly SupportedExtensions As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase) From {
        "mp4", "m4v", "mov", "wmv", "avi", "asf"
    }

    Private _Initialized As Boolean
    Private _CurrentVideo As String = ""
    Private _NotifyOnOpen As Boolean
    Private _SuspendedVideo As String = ""
    Private _SuspendedForTransfer As Boolean

    ''' <summary>
    ''' 背景视频文件夹的完整路径。
    ''' </summary>
    Public ReadOnly Property VideoFolder As String
        Get
            Return Paths.Base & "PCL\Video\"
        End Get
    End Property

    ''' <summary>
    ''' 判断文件是否为支持尝试播放的视频文件。
    ''' </summary>
    Public Function IsSupportedVideoFile(Address As String) As Boolean
        Return Not String.IsNullOrEmpty(Address) AndAlso SupportedExtensions.Contains(PathUtils.GetExtension(Address))
    End Function

    ''' <summary>
    ''' 创建视频文件夹并返回其中所有候选视频文件。
    ''' </summary>
    Public Function EnumerateVideoFiles() As List(Of String)
        DirectoryUtils.Create(VideoFolder)
        Return DirectoryUtils.EnumerateFiles(VideoFolder, True).Where(AddressOf IsSupportedVideoFile).ToList()
    End Function

    Private Function GetVideoVolume() As Double
        Return Math.Max(0, Math.Min(1, Settings.Get(Of Integer)("UiVideoVolume") / 1000.0))
    End Function

    Private Sub EnsureInitialized()
        If _Initialized OrElse FrmMain Is Nothing Then Return
        Dim Back = FrmMain.VideoBack
        If Back Is Nothing Then Return
        AddHandler Back.VideoOpened, AddressOf OnVideoOpened
        AddHandler Back.VideoFailed, AddressOf OnVideoFailed
        Back.Volume = GetVideoVolume()
        ApplyVideoAudioMute()
        _Initialized = True
    End Sub

    ''' <summary>
    ''' 根据视频声音开关、游戏运行与启动器最小化状态更新播放器静音状态。
    ''' </summary>
    Private Sub ApplyVideoAudioMute()
        If FrmMain Is Nothing OrElse FrmMain.VideoBack Is Nothing Then Return
        FrmMain.VideoBack.IsMuted = ShouldMuteVideoAudio(FrmMain.WindowState = WindowState.Minimized)
    End Sub

    Private Function ShouldMuteVideoAudio(IsMinimized As Boolean) As Boolean
        Return Not Settings.Get(Of Boolean)("UiVideoAudio") OrElse ModWatcher.HasRunningMinecraft OrElse IsMinimized
    End Function

    ''' <summary>
    ''' 刷新背景视频及设置页 UI。
    ''' </summary>
    ''' <param name="IsHint">是否在刷新后显示提示。</param>
    ''' <param name="Refresh">是否随机加载并播放视频。</param>
    Public Sub VideoRefresh(IsHint As Boolean, Refresh As Boolean)
        Try
            EnsureInitialized()
            Dim Videos = EnumerateVideoFiles()
            If FrmSetupUI IsNot Nothing Then FrmSetupUI.VideoRefreshUI(Videos.Count)
            If Not Videos.Any() Then
                If Refresh Then
                    Dim HadVideo = Not String.IsNullOrEmpty(_CurrentVideo)
                    VideoStopPlayback()
                    If IsHint Then Hint(If(HadVideo, "背景视频已清除！", "未检测到可用的背景视频！"), If(HadVideo, HintType.Green, HintType.Red))
                End If
                Return
            End If
            If Not Refresh OrElse _SuspendedForTransfer Then Return
            If FrmMain Is Nothing OrElse FrmMain.VideoBack Is Nothing Then Return

            Dim Address As String = RandomOne(Videos)
            Logger.Info($"加载背景视频：{Address}")
            _CurrentVideo = Address
            _NotifyOnOpen = IsHint
            FrmMain.VideoBack.Volume = GetVideoVolume()
            ApplyVideoAudioMute()
            FrmMain.VideoBack.LoadVideo(Address)
        Catch ex As Exception
            _NotifyOnOpen = False
            Logger.Error(ex, "刷新背景视频时出现未知错误")
        End Try
    End Sub

    ''' <summary>
    ''' 停止当前视频并清除当前选中的路径。
    ''' </summary>
    Public Sub VideoStopPlayback()
        _NotifyOnOpen = False
        _CurrentVideo = ""
        If FrmMain IsNot Nothing AndAlso FrmMain.VideoBack IsNot Nothing Then FrmMain.VideoBack.StopVideo()
    End Sub

    ''' <summary>
    ''' 停止播放并删除背景视频文件夹中的所有文件，然后恢复其设置页状态。
    ''' </summary>
    Public Function VideoClear() As Boolean
        Try
            VideoStopPlayback()
            DirectoryUtils.Delete(Paths.Base & "PCL\Video")
            VideoRefresh(False, True)
            Return True
        Catch ex As Exception
            Logger.Error(ex, "清空背景视频失败", LogBehavior.Alert)
            VideoRefresh(False, True)
            Return False
        End Try
    End Function

    Private Sub OnVideoOpened(sender As Object, e As EventArgs)
        If Not _NotifyOnOpen Then Return
        _NotifyOnOpen = False
        If Not String.IsNullOrEmpty(_CurrentVideo) Then
            Hint("背景视频已刷新：" & PathUtils.GetLastPart(_CurrentVideo), HintType.Green, False)
        End If
    End Sub

    Private Sub OnVideoFailed(sender As Object, e As VideoBackgroundFailedEventArgs)
        Dim Address = _CurrentVideo
        _CurrentVideo = ""
        _NotifyOnOpen = False
        Dim FileName = If(String.IsNullOrEmpty(Address), "未知文件", PathUtils.GetLastPart(Address))
        Logger.Warn(e.ErrorException, $"播放背景视频失败（{Address}）")
        Hint("播放背景视频失败（" & FileName & "）：请转换为系统支持的视频格式（推荐 H.264/AAC MP4 或 WMV）", HintType.Red, False)
    End Sub

    ''' <summary>
    ''' 视频声音开关变化时同步播放器静音状态与背景音乐停用状态。
    ''' </summary>
    Public Sub VideoAudioChanged(Value As Object)
        If FrmSetupUI IsNot Nothing Then FrmSetupUI.VideoAudioRefreshUI()
        If FrmMain Is Nothing OrElse Not FrmMain.IsLoaded OrElse FrmMain.VideoBack Is Nothing Then Return
        Dim AudioOn = CBool(Value)
        FrmMain.VideoBack.Volume = GetVideoVolume()
        If Not AudioOn Then FrmMain.VideoBack.IsMuted = True
        ModMusic.MusicHandleVideoAudioChanged(AudioOn)
        ApplyVideoAudioMute()
    End Sub

    ''' <summary>
    ''' 视频音量设置变化时立即更新播放器音量。
    ''' </summary>
    Public Sub VideoVolumeChanged(Value As Object)
        If FrmMain Is Nothing OrElse FrmMain.VideoBack Is Nothing Then Return
        FrmMain.VideoBack.Volume = Math.Max(0, Math.Min(1, CInt(Value) / 1000.0))
    End Sub

    ''' <summary>
    ''' 游戏启动后暂停背景视频音频，视频画面继续播放。
    ''' </summary>
    Public Sub VideoPauseAudioForGame()
        ApplyVideoAudioMute()
        If Settings.Get(Of Boolean)("UiVideoAudio") AndAlso FrmMain IsNot Nothing AndAlso FrmMain.VideoBack IsNot Nothing AndAlso ModWatcher.HasRunningMinecraft Then
            Logger.Info("已根据设置，在启动后暂停背景视频音频")
        End If
    End Sub

    ''' <summary>
    ''' 游戏退出后按视频声音开关恢复背景视频音频。
    ''' </summary>
    Public Sub VideoResumeAudioForGame()
        ApplyVideoAudioMute()
        If Settings.Get(Of Boolean)("UiVideoAudio") AndAlso FrmMain IsNot Nothing AndAlso FrmMain.VideoBack IsNot Nothing AndAlso
           Not ModWatcher.HasRunningMinecraft AndAlso FrmMain.WindowState <> WindowState.Minimized Then
            Logger.Info("已根据设置，在结束后恢复背景视频音频")
        End If
    End Sub

    ''' <summary>
    ''' 启动器最小化时静音背景视频，恢复后按声音开关与游戏状态重新判断。
    ''' </summary>
    Public Sub VideoWindowStateChanged()
        ApplyVideoAudioMute()
    End Sub

    ''' <summary>
    ''' 在读写启动器配置前释放视频文件句柄。
    ''' </summary>
    Public Sub VideoSuspendForSettingsTransfer()
        If _SuspendedForTransfer Then Return
        If FrmMain Is Nothing OrElse FrmMain.VideoBack Is Nothing Then Return
        _SuspendedVideo = _CurrentVideo
        _SuspendedForTransfer = True
        _NotifyOnOpen = False
        FrmMain.VideoBack.StopVideo()
    End Sub

    ''' <summary>
    ''' 配置操作失败或结束且应用未退出时恢复原先选中的视频。
    ''' </summary>
    Public Sub VideoResumeAfterSettingsTransfer()
        If Not _SuspendedForTransfer Then Return
        _SuspendedForTransfer = False
        Dim Address = _SuspendedVideo
        _SuspendedVideo = Nothing
        If FrmMain Is Nothing OrElse FrmMain.VideoBack Is Nothing Then Return
        EnsureInitialized()
        If String.IsNullOrEmpty(Address) Then Return
        If Not FileUtils.Exists(Address) OrElse Not IsSupportedVideoFile(Address) Then
            _CurrentVideo = ""
            VideoRefresh(False, True)
            Return
        End If
        Try
            _CurrentVideo = Address
            _NotifyOnOpen = False
            FrmMain.VideoBack.Volume = GetVideoVolume()
            ApplyVideoAudioMute()
            Logger.Info($"恢复背景视频：{Address}")
            FrmMain.VideoBack.LoadVideo(Address)
        Catch ex As Exception
            _CurrentVideo = ""
            Logger.Error(ex, "恢复背景视频时出现未知错误")
        End Try
    End Sub

    ''' <summary>
    ''' 关闭启动器前停止视频并释放文件句柄。
    ''' </summary>
    Public Sub VideoClose()
        _SuspendedForTransfer = False
        _SuspendedVideo = Nothing
        _NotifyOnOpen = False
        _CurrentVideo = ""
        If FrmMain IsNot Nothing AndAlso FrmMain.VideoBack IsNot Nothing Then FrmMain.VideoBack.StopVideo()
    End Sub

End Module
