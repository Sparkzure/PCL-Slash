'由于包含加解密等安全信息，本文件中的部分代码已被删除

Friend Module ModSecret

    '标注 PCL 的不同分支，仅用于替换标记
    Public Const VersionBranchMain As String = "Slash"
    '在开源版的注册表与常规版的注册表隔离，以防数据冲突
    Public Const RegFolder As String = BrandName
    '用于微软登录的 ClientId
    Public OAuthClientId As String = If(Environment.GetEnvironmentVariable("PCL_MS_CLIENT_ID"), "")
    'CurseForge API Key
    Public CurseForgeAPIKey As String = If(Environment.GetEnvironmentVariable("PCL_CURSEFORGE_API_KEY"), "")
    'CNB API Token 用于检查CNB镜像源 Tags
    Public CnbTagsToken As String = If(Environment.GetEnvironmentVariable("CNB_TAGS_TOKEN"), "")

#Region "网络鉴权"

    Friend Function SecretCdnSign(UrlWithMark As String) As String
        If Not UrlWithMark.EndsWithF("{CDN}") Then Return UrlWithMark
        Return UrlWithMark.Replace("{CDN}", "").Replace(" ", "%20")
    End Function
    ''' <summary>
    ''' 设置 Headers 的 UA、Referer。
    ''' </summary>
    Friend Sub SecretHeadersSign(Url As String, ByRef Req As HttpRequestMessage, Optional SimulateBrowserHeaders As Boolean = False)
        If Not Req.Headers.UserAgent.Any Then
            If Url.Contains("baidupcs.com") OrElse Url.Contains("baidu.com") Then
                Req.Headers.Add("User-Agent", "LogStatistic")  '#4951
            ElseIf SimulateBrowserHeaders Then
                Req.Headers.Add("User-Agent", $"{BrandName}/{VersionBaseName}.{CInt(BuildType)} Mozilla/5.0 AppleWebKit/537.36 Chrome/63.0.3239.132 Safari/537.36")
            Else
                Req.Headers.Add("User-Agent", $"{BrandName}/{VersionBaseName}.{CInt(BuildType)}")
            End If
        End If
        If Not SimulateBrowserHeaders Then Req.Headers.Add("Referer", SourceRepository)
        If Url.Contains("api.curseforge.com") OrElse Url.Contains("forgecdn.net") Then Req.Headers.Add("x-api-key", CurseForgeAPIKey)
    End Sub

#End Region

#Region "主题"

    '主题在代码、界面及配置中统一使用语义化字符串。
    Public NotInheritable Class LauncherTheme
        Private Sub New()
        End Sub
        Public Const TotoroBlue As String = "totoro-blue"
        Public Const LemonCyan As String = "lemon-cyan"
        Public Const GrassGreen As String = "grass-green"
        Public Const PineappleYellow As String = "pineapple-yellow"
        Public Const OakBrown As String = "oak-brown"
        Public Const MonochromeBlack As String = "monochrome-black"
        Public Const LoyalPink As String = "loyal-pink"
        Public Const MysteryPurple As String = "mystery-purple"
        Public Const ActiveOrange As String = "active-orange"
        Public Const DelayedRed As String = "delayed-red"
        Public Const GeekBlue As String = "geek-blue"
        Public Const FunnyRainbow As String = "funny-rainbow"
        Public Const LuckyRainbow As String = "lucky-rainbow"
        Public Const Custom As String = "custom"
        Public Const TianyiBlue As String = "tianyi-blue"
        Public Const CangGreen As String = "cang-green"
    End Class
    Public Const DefaultThemeKey As String = LauncherTheme.TianyiBlue
    Private ReadOnly HiddenThemes As String() = {
        LauncherTheme.MonochromeBlack, LauncherTheme.LoyalPink, LauncherTheme.MysteryPurple, LauncherTheme.ActiveOrange,
        LauncherTheme.DelayedRed, LauncherTheme.GeekBlue, LauncherTheme.FunnyRainbow, LauncherTheme.LuckyRainbow}
    Private ReadOnly ThemeTitleTextureFiles As New Dictionary(Of String, String)(StringComparer.Ordinal) From {
        {LauncherTheme.TianyiBlue, "LuoTianyi.png"},
        {LauncherTheme.CangGreen, "HatsuneMiku.png"},
        {LauncherTheme.MonochromeBlack, "Scratches.png"},
        {LauncherTheme.LoyalPink, "Stars.png"},
        {LauncherTheme.MysteryPurple, "Swirls.png"},
        {LauncherTheme.ActiveOrange, "Bubbles.png"},
        {LauncherTheme.DelayedRed, "Dinosaur.png"},
        {LauncherTheme.GeekBlue, "BinaryDigits.png"},
        {LauncherTheme.FunnyRainbow, "FunnyFaces.png"},
        {LauncherTheme.LuckyRainbow, "SsrStars.png"}}
    Public Color1 As New MyColor(38, 62, 74)
    Public Color2 As New MyColor(22, 124, 166)
    Public Color3 As New MyColor(22, 143, 194)
    Public Color4 As New MyColor(102, 204, 255) '#66CCFF
    Public Color5 As New MyColor(179, 230, 255)
    Public Color6 As New MyColor(214, 241, 255)
    Public Color7 As New MyColor(229, 246, 255)
    Public Color8 As New MyColor(240, 250, 255)
    Public ColorBg0 As New MyColor(179, 230, 255)
    Public ColorBg1 As New MyColor(190, Color7)
    Public ColorGray1 As New MyColor(64, 64, 64)
    Public ColorGray2 As New MyColor(115, 115, 115)
    Public ColorGray3 As New MyColor(140, 140, 140)
    Public ColorGray4 As New MyColor(166, 166, 166)
    Public ColorGray5 As New MyColor(204, 204, 204)
    Public ColorGray6 As New MyColor(235, 235, 235)
    Public ColorGray7 As New MyColor(240, 240, 240)
    Public ColorGray8 As New MyColor(245, 245, 245)
    Public ColorSemiTransparent As New MyColor(1, Color8)

    Public CurrentTheme As String = DefaultThemeKey
    Public ReadOnly Property IsDarkTheme As Boolean
        Get
            Return Settings.Get(Of Boolean)("UiThemeDarkMode")
        End Get
    End Property
    Public ColorHue As Integer = 210, ColorSat As Integer = 85, ColorLightAdjust As Integer = 0, ColorHueTopbarDelta As OneOf(Of Integer, Integer()) = 0
    Public ThemeDontClick As Integer = 0

    Public Sub ThemeRefresh(Optional NewTheme As String = Nothing)
        Try
            NewTheme = If(NewTheme, CurrentTheme)
            If Not ThemeCheckOne(NewTheme) Then
                NewTheme = DefaultThemeKey
                Settings.Set("UiThemeSelected", DefaultThemeKey)
            End If
            CurrentTheme = NewTheme

            '开源版本不包含上游的配色切换实现，为保留的主题提供独立配色。
            ColorHue = 210 : ColorSat = 85 : ColorLightAdjust = 0 : ColorHueTopbarDelta = 0
            Select Case CurrentTheme
                Case LauncherTheme.LemonCyan '甜柠青
                    ColorHue = 180 : ColorSat = 75
                Case LauncherTheme.GrassGreen '小草绿
                    ColorHue = 120 : ColorSat = 65
                Case LauncherTheme.PineappleYellow '菠萝黄
                    ColorHue = 50 : ColorSat = 75
                Case LauncherTheme.OakBrown '橡木棕
                    ColorHue = 30 : ColorSat = 60 : ColorLightAdjust = -8
                Case LauncherTheme.MonochromeBlack '玄素黑
                    ColorSat = 0 : ColorLightAdjust = -10
                Case LauncherTheme.LoyalPink '铁杆粉
                    ColorHue = 335 : ColorSat = 75
                Case LauncherTheme.MysteryPurple '神秘紫
                    ColorHue = 270 : ColorSat = 65
                Case LauncherTheme.ActiveOrange '活跃橙
                    ColorHue = 25 : ColorSat = 85
                Case LauncherTheme.DelayedRed '跳票红
                    ColorHue = 0 : ColorSat = 80
                Case LauncherTheme.GeekBlue '极客蓝
                    ColorHue = 220 : ColorSat = 100 : ColorLightAdjust = -10
                Case LauncherTheme.FunnyRainbow '滑稽彩
                    ColorHue = CInt((GetTimeMs() \ 80) Mod 360)
                    ColorSat = 80 : ColorHueTopbarDelta = 45
                Case LauncherTheme.LuckyRainbow '欧皇彩
                    ColorHue = 260 : ColorSat = 80
                    ColorHueTopbarDelta = New Integer() {-120, 0, 120}
                Case LauncherTheme.Custom '自定义
                    ColorHue = Settings.Get(Of Integer)("UiThemeCustomHue")
                    ColorSat = Settings.Get(Of Integer)("UiThemeCustomSaturation")
                    ColorLightAdjust = Settings.Get(Of Integer)("UiThemeCustomLightness") - 20
                    ColorHueTopbarDelta = Settings.Get(Of Integer)("UiThemeCustomGradient")
                Case DefaultThemeKey '天依蓝
                    ColorHue = 200 : ColorSat = 100
                Case LauncherTheme.CangGreen '苍绿色
                    ColorHue = 176 : ColorSat = 55
            End Select

            Color1 = New MyColor().FromHSL2(ColorHue, ColorSat * 0.2, 25 + ColorLightAdjust * 0.3)
            Color2 = New MyColor().FromHSL2(ColorHue, ColorSat, 45 + ColorLightAdjust)
            Color3 = New MyColor().FromHSL2(ColorHue, ColorSat, 55 + ColorLightAdjust)
            Color4 = New MyColor().FromHSL2(ColorHue, ColorSat, 65 + ColorLightAdjust)
            Color5 = New MyColor().FromHSL2(ColorHue, ColorSat, 80 + ColorLightAdjust * 0.4)
            Color6 = New MyColor().FromHSL2(ColorHue, ColorSat, 91 + ColorLightAdjust * 0.1)
            Color7 = New MyColor().FromHSL2(ColorHue, ColorSat, 95)
            Color8 = New MyColor().FromHSL2(ColorHue, ColorSat, 97)
            If CurrentTheme = DefaultThemeKey Then
                '浅蓝用于高亮和装饰，交互文字使用更深的同色系，保证浅色背景上的辨识度。
                Color1 = New MyColor(38, 62, 74)
                Color2 = New MyColor(22, 124, 166)
                Color3 = New MyColor(22, 143, 194)
                Color4 = New MyColor(102, 204, 255)
                Color5 = New MyColor(179, 230, 255)
                Color6 = New MyColor(214, 241, 255)
                Color7 = New MyColor(229, 246, 255)
                Color8 = New MyColor(240, 250, 255)
            ElseIf CurrentTheme = LauncherTheme.CangGreen Then
                Color1 = New MyColor(38, 62, 60)
                Color2 = New MyColor(26, 129, 122)
                Color3 = New MyColor(31, 145, 137)
                Color4 = New MyColor(57, 197, 187) '#39C5BB
                Color5 = New MyColor(156, 226, 221)
                Color6 = New MyColor(208, 240, 237)
                Color7 = New MyColor(226, 246, 244)
                Color8 = New MyColor(239, 251, 249)
            End If
            If IsDarkTheme Then
                '沿用所选主题的强调色，提亮交互文字，并以同色系点缀深色表面。
                Dim Accent = Color4
                Dim White As New MyColor(255, 255, 255)
                Color1 = New MyColor("#E5E9F0")
                Color2 = Accent * 0.3 + White * 0.7
                Color3 = Accent * 0.4 + White * 0.6
                Color4 = Accent * 0.2 + White * 0.8
                Color5 = Accent * 0.18 + New MyColor("#344151") * 0.82
                Color6 = Accent * 0.08 + New MyColor("#263140") * 0.92
                Color7 = Accent * 0.05 + New MyColor("#222D3B") * 0.95
                Color8 = Accent * 0.03 + New MyColor("#1E2835") * 0.97
            End If
            ThemeRefreshSurfaces()
            MyCard.RefreshCardOpacity(Settings.Get(Of Integer)("UiCardOpacity"))
            FormMain.RefreshSidebarOpacity(Settings.Get(Of Integer)("UiSidebarOpacity"))
            ColorBg0 = If(IsDarkTheme, New MyColor("#4F5E73") * 0.8 + Color3 * 0.2, Color4 * 0.4 + Color5 * 0.4 + ColorGray4 * 0.2)
            ColorBg1 = New MyColor(190, Color7)

            ColorSemiTransparent = New MyColor(1, Color8)
            Application.Current.Resources("ColorBrush1") = New SolidColorBrush(Color1)
            Application.Current.Resources("ColorBrush2") = New SolidColorBrush(Color2)
            Application.Current.Resources("ColorBrush3") = New SolidColorBrush(Color3)
            Application.Current.Resources("ColorBrush4") = New SolidColorBrush(Color4)
            Application.Current.Resources("ColorBrush5") = New SolidColorBrush(Color5)
            Application.Current.Resources("ColorBrush6") = New SolidColorBrush(Color6)
            Application.Current.Resources("ColorBrush7") = New SolidColorBrush(Color7)
            Application.Current.Resources("ColorBrush8") = New SolidColorBrush(Color8)
            '下拉项悬停与选中共用同一高亮色，暗色模式在相邻层级之间取中间值以提升亮度。
            Dim PopupItemHighlight As MyColor = If(IsDarkTheme, Color6 * 0.5 + Color5 * 0.5, Color6)
            Application.Current.Resources("ColorBrushPopupItemHighlight") = New SolidColorBrush(PopupItemHighlight)
            Application.Current.Resources("ColorBrushBg0") = New SolidColorBrush(ColorBg0)
            Application.Current.Resources("ColorBrushBg1") = New SolidColorBrush(ColorBg1)
            Application.Current.Resources("ColorObject1") = CType(Color1, Color)
            Application.Current.Resources("ColorObject2") = CType(Color2, Color)
            Application.Current.Resources("ColorObject3") = CType(Color3, Color)
            Application.Current.Resources("ColorObject4") = CType(Color4, Color)
            Application.Current.Resources("ColorObject5") = CType(Color5, Color)
            Application.Current.Resources("ColorObject6") = CType(Color6, Color)
            Application.Current.Resources("ColorObject7") = CType(Color7, Color)
            Application.Current.Resources("ColorObject8") = CType(Color8, Color)
            Application.Current.Resources("ColorObjectBg0") = CType(ColorBg0, Color)
            Application.Current.Resources("ColorObjectBg1") = CType(ColorBg1, Color)
            Application.Current.Resources("ColorObjectShadow") = CType(If(IsDarkTheme, New MyColor(0, 0, 0), Color1), Color)
            Application.Current.Resources("ColorBrushTitleText") = New SolidColorBrush(If(IsDarkTheme, Color1, Color8))
            ThemeRefreshMain()
        Catch ex As Exception
            Logger.Error(ex, "刷新主题颜色失败", LogBehavior.Toast)
        End Try
    End Sub
    Private Sub ThemeRefreshSurfaces()
        '表面和中性色随手动选择的明暗模式切换；切回浅色时完整恢复，避免缓存页面保留暗色。
        Static LastDark As Boolean? = Nothing
        If LastDark.HasValue AndAlso LastDark.Value = IsDarkTheme Then Return
        Static TooltipsInitialized As Boolean = False
        If Not TooltipsInitialized Then
            TooltipsInitialized = True
            '显式停用现代提示框时，原生提示框仍使用当前主题的应用样式。
            EventManager.RegisterClassHandler(GetType(ToolTip), ToolTip.OpenedEvent,
                New RoutedEventHandler(AddressOf ThemeBindNativeTooltip), True)
        End If
        Dim Grays = If(IsDarkTheme,
            New String() {"#D4DBE5", "#BAC4D0", "#A5B0BF", "#98A7BC", "#65748A", "#303A49", "#27313F", "#222B38"},
            New String() {"#404040", "#737373", "#8C8C8C", "#A6A6A6", "#CCCCCC", "#EBEBEB", "#F0F0F0", "#F5F5F5"})
        ColorGray1 = New MyColor(Grays(0)) : ColorGray2 = New MyColor(Grays(1))
        ColorGray3 = New MyColor(Grays(2)) : ColorGray4 = New MyColor(Grays(3))
        ColorGray5 = New MyColor(Grays(4)) : ColorGray6 = New MyColor(Grays(5))
        ColorGray7 = New MyColor(Grays(6)) : ColorGray8 = New MyColor(Grays(7))
        For i = 0 To Grays.Length - 1
            Dim Value As New MyColor(Grays(i))
            Application.Current.Resources("ColorBrushGray" & (i + 1)) = New SolidColorBrush(Value)
            Application.Current.Resources("ColorObjectGray" & (i + 1)) = CType(Value, Color)
        Next
        Dim Surfaces As New Dictionary(Of String, String()) From {
            {"CardBackground", {"#F5FFFFFF", "#F5222B38"}},
            {"PopupBackground", {"#FFFFFF", "#283343"}},
            {"DialogBackground", {"#FBFBFB", "#222B38"}},
            {"HalfWhite", {"#55FFFFFF", "#553C4B60"}},
            {"SemiWhite", {"#BBFFFFFF", "#BB222B38"}},
            {"BackgroundTransparentSidebar", {"#F1FFFFFF", "#F11C2430"}},
            {"TitleSelected", {"#FFFFFF", "#34445B"}},
            {"OnAccent", {"#FFFFFF", "#141B24"}},
            {"MonochromeText", {"#000000", "#FFFFFF"}},
            {"RedBack", {"#80FBDDDD", "#803F232B"}},
            {"RedLight", {"#FF4C4C", "#FF939C"}},
            {"RedDark", {"#CE2111", "#FF9CA4"}},
            {"HintBlueBackground", {"#D9ECFF", "#22394F"}},
            {"HintBlueBorder", {"#1172D4", "#64B5F6"}},
            {"HintBlueText", {"#0F64B8", "#ACD8FF"}},
            {"HintRedBackground", {"#FFDDDF", "#442C36"}},
            {"HintRedBorder", {"#D82929", "#EF7F89"}},
            {"HintRedText", {"#BF0B0B", "#FFB4BC"}},
            {"HintYellowBackground", {"#FFEBD7", "#423626"}},
            {"HintYellowBorder", {"#F57A00", "#E8B468"}},
            {"HintYellowText", {"#D86C00", "#FFD39A"}}}
        For Each Pair In Surfaces
            Application.Current.Resources("ColorBrush" & Pair.Key) = New SolidColorBrush(New MyColor(Pair.Value(If(IsDarkTheme, 1, 0))))
        Next
        If IsDarkTheme Then
            ModernTooltipService.SetColors(DirectCast(Application.Current.Resources("ColorBrushPopupBackground"), Brush),
                                          DirectCast(Application.Current.Resources("ColorBrushGray5"), Brush), New SolidColorBrush(Color1))
        Else
            ModernTooltipService.SetColors()
        End If
        LastDark = IsDarkTheme
    End Sub
    Private Sub ThemeBindNativeTooltip(Sender As Object, e As RoutedEventArgs)
        Dim Tip = DirectCast(Sender, ToolTip)
        '由 WPF 自动创建的提示容器也需要明确查找应用样式；保留调用方提供的自定义样式。
        If Tip.ReadLocalValue(FrameworkElement.StyleProperty) Is DependencyProperty.UnsetValue OrElse Tip.Style Is Nothing Then
            Tip.SetResourceReference(FrameworkElement.StyleProperty, GetType(ToolTip))
        End If
    End Sub
    Friend Sub ThemeRefreshTitle(TitleBar As Grid, TitleImage As MyImage)
        Dim Brush = New LinearGradientBrush With {.EndPoint = New Point(1, 0), .StartPoint = New Point(0, 0)}
        Dim Deltas = ColorHueTopbarDelta.Switch(Function(d) New Integer() {-d, 0, d}, Function(d) d)
        Dim Saturation = ColorSat * If(IsDarkTheme, 0.6, 1)
        Dim Lightness = If(IsDarkTheme, 20 + ColorLightAdjust * 0.2, 48 + ColorLightAdjust)
        Brush.GradientStops.Add(New GradientStop With {.Offset = 0, .Color = New MyColor().FromHSL2(ColorHue + Deltas(0), Saturation, Lightness)})
        Brush.GradientStops.Add(New GradientStop With {.Offset = 0.5, .Color = New MyColor().FromHSL2(ColorHue + Deltas(1), Saturation, Lightness + 6)})
        Brush.GradientStops.Add(New GradientStop With {.Offset = 1, .Color = New MyColor().FromHSL2(ColorHue + Deltas(2), Saturation, Lightness)})
        Brush.Freeze()
        TitleBar.Background = Brush
        TitleImage.Width = Double.NaN
        TitleImage.HorizontalAlignment = HorizontalAlignment.Stretch
        TitleImage.Margin = New Thickness(0)
        TitleImage.Opacity = If(IsDarkTheme, 0.4, 1)
        '通过主题名称查找纹理，文件名直接描述图案内容。
        Dim TextureFile As String = Nothing
        If ThemeTitleTextureFiles.TryGetValue(CurrentTheme, TextureFile) Then
            TitleImage.Source = PathImage & "Themes/" & TextureFile
            TitleImage.Visibility = Visibility.Visible
            If CurrentTheme = LauncherTheme.TianyiBlue OrElse CurrentTheme = LauncherTheme.CangGreen Then
                '角色原图保留在资源中，仅裁取中部装饰带显示；等比缩放，避开右侧窗口按钮。
                Static PortraitTextures As New Dictionary(Of String, BitmapSource)(StringComparer.Ordinal)
                Dim Portrait As BitmapSource = Nothing
                If Not PortraitTextures.TryGetValue(CurrentTheme, Portrait) Then
                    Dim Original = CType(TitleImage.GetValue(Image.SourceProperty), BitmapSource)
                    Portrait = New CroppedBitmap(Original, New Int32Rect(0, 420, Original.PixelWidth, 210))
                    Portrait.Freeze()
                    PortraitTextures.Add(CurrentTheme, Portrait)
                End If
                TitleImage.SetValue(Image.SourceProperty, Portrait)
                TitleImage.Width = Portrait.PixelWidth * TitleBar.Height / Portrait.PixelHeight
                TitleImage.HorizontalAlignment = HorizontalAlignment.Right
                TitleImage.Margin = New Thickness(0, 0, 80, 0)
                TitleImage.Opacity = 0.27
            End If
        Else
            TitleImage.Source = Nothing
            TitleImage.Visibility = Visibility.Collapsed
        End If
    End Sub
    Public Sub ThemeRefreshMain()
        If FrmMain Is Nothing Then Return
        RunInUi(
        Sub()
            If Not FrmMain.IsLoaded Then Return
            ThemeRefreshTitle(FrmMain.PanTitle, FrmMain.ImgTitleTexture)
            FrmMain.PanForm.Background = ThemeCreateBackground()
        End Sub)
    End Sub
    Friend Function ThemeCreateBackground() As Brush
        Dim Result As Brush
        If Settings.Get(Of Boolean)("UiThemeColorfulBackground") Then
            Dim Gradient As New LinearGradientBrush With {.EndPoint = New Point(0.1, 1), .StartPoint = New Point(0.9, 0)}
            Dim Lightness = If(IsDarkTheme, 11, 91)
            Gradient.GradientStops.Add(New GradientStop With {.Offset = -0.1, .Color = New MyColor().FromHSL2(ColorHue - 15, ColorSat * 0.8, Lightness)})
            Gradient.GradientStops.Add(New GradientStop With {.Offset = 0.4, .Color = New MyColor().FromHSL2(ColorHue, ColorSat * 0.8, Lightness)})
            Gradient.GradientStops.Add(New GradientStop With {.Offset = 1.1, .Color = New MyColor().FromHSL2(ColorHue + 15, ColorSat * 0.8, Lightness)})
            Result = Gradient
        Else
            Result = New SolidColorBrush(If(IsDarkTheme, New MyColor("#161D27"), New MyColor(245, 245, 245)))
        End If
        Result.Freeze()
        Return Result
    End Function
    Friend Sub ThemeCheckAll(EffectSetup As Boolean)
        Dim SelectedTheme = Settings.Get(Of String)("UiThemeSelected")
        If Not ThemeCheckOne(SelectedTheme) Then Settings.Set("UiThemeSelected", DefaultThemeKey)
        If EffectSetup Then FrmSetupUI?.RefreshThemeChoices()
    End Sub
    Friend Function ThemeCheckOne(Key As String) As Boolean
        Select Case Key
            Case LauncherTheme.TotoroBlue, LauncherTheme.LemonCyan, LauncherTheme.GrassGreen,
                 LauncherTheme.PineappleYellow, LauncherTheme.OakBrown, LauncherTheme.TianyiBlue, LauncherTheme.CangGreen
                Return True
            Case LauncherTheme.Custom
                Return ThemeHiddenUnlockedCount() >= 5
            Case Else
                Return HiddenThemes.Contains(Key) AndAlso GetUnlockedThemes().Contains(Key)
        End Select
    End Function
    Friend Function ThemeHiddenUnlockedCount() As Integer
        '只计算不同的隐藏主题，忽略普通主题、已移除主题及无效记录。
        Return GetUnlockedThemes().Count
    End Function
    Private Function GetUnlockedThemes() As HashSet(Of String)
        Dim Unlocked As New HashSet(Of String)(StringComparer.Ordinal)
        Dim Saved = Settings.Get(Of String)("UiThemeUnlocked")
        If String.IsNullOrWhiteSpace(Saved) Then Return Unlocked
        Try
            For Each Value In JArray.Parse(Saved)
                If Value.Type = Newtonsoft.Json.Linq.JTokenType.String AndAlso HiddenThemes.Contains(Value.ToString()) Then
                    Unlocked.Add(Value.ToString())
                End If
            Next
        Catch ex As Newtonsoft.Json.JsonException
            '损坏的解锁记录按空列表处理。
        End Try
        Return Unlocked
    End Function
    Friend Sub ThemeUnlockOnStartup(RunCount As Integer, LuckyRoll As Integer)
        If RunCount >= 99 AndAlso ThemeUnlock(LauncherTheme.LoyalPink, False) Then
            MyMsgBox("你已经使用了 99 次 PCL-Slash 啦，感谢你长期以来的支持！" & vbCrLf &
                     "隐藏主题 铁杆粉 已解锁！", "提示")
        End If
        If LuckyRoll = 1 Then ThemeUnlock(LauncherTheme.LuckyRainbow, False, "隐藏主题 欧皇彩 已解锁！")
    End Sub

    Friend Function ThemeUnlock(Key As String, Optional ShowDoubleHint As Boolean = True, Optional UnlockHint As String = Nothing) As Boolean
        If Not HiddenThemes.Contains(Key) Then Return False
        Dim Unlocked = GetUnlockedThemes()
        If Not Unlocked.Add(Key) Then Return False
        Settings.Set("UiThemeUnlocked", New JArray(Unlocked.OrderBy(Function(Value) Value, StringComparer.Ordinal)).ToString(Newtonsoft.Json.Formatting.None))
        RunInUi(
        Sub()
            FrmSetupUI?.RefreshThemeChoices()
            If ShowDoubleHint OrElse UnlockHint IsNot Nothing Then Hint(If(UnlockHint, "发现了新的隐藏主题！"), HintType.Green)
        End Sub)
        Return True
    End Function

#End Region

End Module
