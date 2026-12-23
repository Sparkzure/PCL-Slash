Public Class VideoBackgroundFailedEventArgs
    Inherits EventArgs

    Public ReadOnly Property ErrorException As Exception

    Public Sub New(ex As Exception)
        ErrorException = ex
    End Sub

End Class

Public Class MyVideoBack
    Inherits FrameworkElement

    ''' <summary>
    ''' 当前正在播放的视频路径，未加载时为 Nothing。
    ''' </summary>
    Public Property CurrentSource As String
    ''' <summary>
    ''' 是否已成功打开包含视频轨道的文件。
    ''' </summary>
    Public Property HasVideo As Boolean
    ''' <summary>
    ''' 是否静音。切换时立即应用到已经打开的媒体。
    ''' </summary>
    Public Property IsMuted As Boolean
        Get
            Return _IsMuted
        End Get
        Set(value As Boolean)
            If _IsMuted = value Then Return
            _IsMuted = value
            If _Player IsNot Nothing Then _Player.IsMuted = value
        End Set
    End Property
    ''' <summary>
    ''' 播放音量，范围 0 到 1。切换时立即应用到已经打开的媒体。
    ''' </summary>
    Public Property Volume As Double
        Get
            Return _Volume
        End Get
        Set(value As Double)
            value = Math.Max(0, Math.Min(1, value))
            If _Volume = value Then Return
            _Volume = value
            If _Player IsNot Nothing Then _Player.Volume = value
        End Set
    End Property

    Private _Player As MediaPlayer
    Private _IsMuted As Boolean = True
    Private _Volume As Double = 1

    Public Event VideoOpened As EventHandler
    Public Event VideoFailed As EventHandler(Of VideoBackgroundFailedEventArgs)

    Public Sub New()
        ClipToBounds = True
        IsHitTestVisible = False
        Focusable = False
    End Sub

    ''' <summary>
    ''' 停止当前视频并加载新视频。加载成功后会循环播放，切换前请先调用 <see cref="StopVideo"/>。
    ''' </summary>
    Public Sub LoadVideo(Address As String)
        StopVideo()
        If String.IsNullOrEmpty(Address) Then Return

        Dim Player As New MediaPlayer With {
            .Volume = Me.Volume,
            .IsMuted = Me.IsMuted
        }
        _Player = Player
        CurrentSource = Address
        AddHandler Player.MediaOpened, AddressOf Player_MediaOpened
        AddHandler Player.MediaFailed, AddressOf Player_MediaFailed
        AddHandler Player.MediaEnded, AddressOf Player_MediaEnded
        Try
            Player.Open(New Uri(Address, UriKind.Absolute))
            Player.Play()
        Catch ex As Exception
            StopVideo()
            RaiseEvent VideoFailed(Me, New VideoBackgroundFailedEventArgs(ex))
        End Try
    End Sub

    ''' <summary>
    ''' 停止播放并关闭媒体源，释放文件句柄。
    ''' </summary>
    Public Sub StopVideo()
        Dim PlayerToClose = _Player
        _Player = Nothing
        HasVideo = False
        CurrentSource = Nothing
        Visibility = Visibility.Collapsed
        If PlayerToClose IsNot Nothing Then
            RemoveHandler PlayerToClose.MediaOpened, AddressOf Player_MediaOpened
            RemoveHandler PlayerToClose.MediaFailed, AddressOf Player_MediaFailed
            RemoveHandler PlayerToClose.MediaEnded, AddressOf Player_MediaEnded
            Try
                PlayerToClose.Stop()
            Catch
            End Try
            Try
                PlayerToClose.Close()
            Catch
            End Try
        End If
        InvalidateVisual()
    End Sub

    Private Sub Player_MediaOpened(sender As Object, e As EventArgs)
        If _Player IsNot sender Then Return
        Dim Player = DirectCast(sender, MediaPlayer)
        If Player.NaturalVideoWidth <= 0 OrElse Player.NaturalVideoHeight <= 0 Then
            StopVideo()
            RaiseEvent VideoFailed(Me, New VideoBackgroundFailedEventArgs(New InvalidDataException("视频文件不包含可显示的图像轨道。")))
            Return
        End If
        HasVideo = True
        Visibility = Visibility.Visible
        InvalidateVisual()
        RaiseEvent VideoOpened(Me, EventArgs.Empty)
    End Sub

    Private Sub Player_MediaFailed(sender As Object, e As ExceptionEventArgs)
        If _Player IsNot sender Then Return
        Dim Ex = e.ErrorException
        StopVideo()
        RaiseEvent VideoFailed(Me, New VideoBackgroundFailedEventArgs(Ex))
    End Sub

    Private Sub Player_MediaEnded(sender As Object, e As EventArgs)
        If _Player IsNot sender Then Return
        Try
            _Player.Position = TimeSpan.Zero
            _Player.Play()
        Catch ex As Exception
            StopVideo()
            RaiseEvent VideoFailed(Me, New VideoBackgroundFailedEventArgs(ex))
        End Try
    End Sub

    Protected Overrides Sub OnRender(drawingContext As DrawingContext)
        MyBase.OnRender(drawingContext)
        If Not HasVideo OrElse _Player Is Nothing Then Return
        Dim Width = ActualWidth
        Dim Height = ActualHeight
        If Width <= 0 OrElse Height <= 0 Then Return

        Dim VideoWidth = _Player.NaturalVideoWidth
        Dim VideoHeight = _Player.NaturalVideoHeight
        If VideoWidth <= 0 OrElse VideoHeight <= 0 Then Return
        Dim Scale = Math.Max(Width / VideoWidth, Height / VideoHeight)
        Dim RenderWidth = VideoWidth * Scale
        Dim RenderHeight = VideoHeight * Scale
        Dim Target = New Rect((Width - RenderWidth) / 2, (Height - RenderHeight) / 2, RenderWidth, RenderHeight)
        drawingContext.PushClip(New RectangleGeometry(New Rect(0, 0, Width, Height)))
        drawingContext.DrawVideo(_Player, Target)
        drawingContext.Pop()
    End Sub

    Protected Overrides Sub OnRenderSizeChanged(sizeInfo As SizeChangedInfo)
        MyBase.OnRenderSizeChanged(sizeInfo)
        InvalidateVisual()
    End Sub

End Class
