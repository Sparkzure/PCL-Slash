Imports System.Text.RegularExpressions

'只读取发布信息和打开网页，程序更新由用户手动完成。
Public Module ModLauncherUpdate
    Public Const LauncherReleasesUrl As String = "https://slash.lecyn.cn/"
    Public Const LauncherCnbTagsUrl As String = "https://api.cnb.cool/sparkzure/PCL-Slash/-/git/tags"
    Private LatestReleaseTag As String
    Private ReadOnly ReleaseLock As New Object

    Public LauncherReleaseLoader As New LoaderTask(Of Integer, Integer)("启动器更新通知", AddressOf CheckLauncherReleases,
        Priority:=ThreadPriority.BelowNormal) With {.ReloadTimeout = 1000 * 60 * 60}

    '仅显示版本号和手动更新说明，不展示更新日志。
    Public Sub ShowLauncherUpdateDialog(Optional NewVersion As String = Nothing)
        Dim Message = If(String.IsNullOrEmpty(NewVersion), "", $"发现新版本：{NewVersion}{vbCrLf}{vbCrLf}") &
            $"请前往下载页面自行下载新版本，解压后退出启动器，将新版 EXE 替换当前的 {LauncherFileName}，再重新打开即可完成更新。{vbCrLf}{vbCrLf}请保留原有的 PCL 文件夹和游戏文件夹，以继续使用已有设置与游戏。"
        If MyMsgBox(Message, "启动器更新", "前往下载", "取消") = 1 Then OpenWebsite(LauncherReleasesUrl)
    End Sub

    Private Sub CheckLauncherReleases()
        If Not Settings.Get(Of Boolean)("SystemLauncherUpdateNotify") Then
            HintLauncherUpdateStatus("更新检查已关闭")
            Return
        End If
        HintLauncherUpdateStatus("正在获取……")
        Try
            Dim Channel = GetLauncherUpdateChannel(VersionBaseName, BuildType = BuildTypes.Release)
            Dim Source = Settings.Get(Of Integer)("SystemLauncherUpdateSource")
            Dim ApiUrl = GetLauncherTagsApiUrl(Source, Settings.Get(Of String)("SystemLauncherUpdateCustomSource"))
            Dim Response As String
            If Source = 3 Then
                If String.IsNullOrWhiteSpace(CnbTagsToken) Then Throw New InvalidOperationException("未配置 CNB Tags 访问令牌。")
                Response = NetRequestByClient(ApiUrl, Accept:="application/vnd.cnb.api+json", Timeout:=15000,
                    Headers:={{"Authorization", "Bearer " & CnbTagsToken}}, RequireJson:=True)
            Else
                Response = NetRequestByClient(ApiUrl, Accept:="application/vnd.github+json", Timeout:=15000,
                    Headers:={{"X-GitHub-Api-Version", "2022-11-28"}}, RequireJson:=True)
            End If
            Dim Tags = ParseLauncherTags(Response)
            Dim Latest = FindLatestLauncherTag(Tags, Channel)
            If Latest Is Nothing Then
                HintLauncherUpdateStatus("暂无可用发布")
                Return
            End If
            ApplyLauncherReleaseStatus(Latest("name").ToString())
        Catch ex As Exception
            '网络错误、API 限流或尚无正式发布时，不影响启动，也不误报为最新版。
            If TypeOf ex Is HttpRequestCodeException AndAlso CType(ex, HttpRequestCodeException).StatusCode = Net.HttpStatusCode.NotFound Then
                HintLauncherUpdateStatus("暂无可用发布")
            Else
                HintLauncherUpdateStatus("获取失败", HintType.Red)
            End If
            Logger.Warn(ex, "获取启动器更新标签失败")
        End Try
    End Sub

    Friend Function ParseLauncherTags(Response As String) As JArray
        Dim Data = JToken.Parse(Response)
        If TypeOf Data Is JArray Then Return DirectCast(Data, JArray)
        If TypeOf Data Is JObject Then Return New JArray(Data)
        Throw New ArgumentException("更新检查源返回的标签数据格式无效。")
    End Function

    Friend Sub ApplyLauncherReleaseStatus(Tag As String)
        Dim Comparison = CompareLauncherVersions(Tag, VersionBaseName)
        If Not Comparison.HasValue Then
            HintLauncherUpdateStatus("无法识别版本信息", HintType.Red)
            Return
        End If
        SyncLock ReleaseLock
            LatestReleaseTag = Tag
        End SyncLock
        HintLauncherUpdateStatus(If(Comparison.Value <= 0, "此为最新版本", $"发现新版 {Tag}"), HintType.Green)
        If Comparison.Value <= 0 Then Return
        RunInUi(Sub()
                    If Not ShouldNotifyLauncherRelease(Tag) Then Return
                    Settings.Set("HintLauncherReleaseTag", Tag)
                    ShowLauncherUpdateDialog(Tag)
                End Sub, ForceWaitUntilLoaded:=True)
    End Sub

    Friend Function ShouldNotifyLauncherRelease(Tag As String) As Boolean
        If IsProgramEnding OrElse Not Settings.Get(Of Boolean)("SystemLauncherUpdateNotify") Then Return False
        Dim Comparison = CompareLauncherVersions(Tag, VersionBaseName)
        Return Comparison.HasValue AndAlso Comparison.Value > 0 AndAlso Settings.Get(Of String)("HintLauncherReleaseTag") <> Tag
    End Function

    Friend Function GetLauncherTagsApiUrl(Source As Integer, CustomSource As String) As String
        Dim ApiUrl = SourceRepository.Replace("https://github.com/", "https://api.github.com/repos/") & "/tags?per_page=100"
        Select Case Source
            Case 0
                Return ApiUrl
            Case 1
                Return "https://gh-proxy.com/" & ApiUrl
            Case 2
                Dim Address = If(CustomSource, "").Trim()
                If Address = "" Then Throw New ArgumentException("请输入自定义 GitHub API 源地址。")
                Dim Target As Uri = Nothing
                If Not Uri.TryCreate(Address, UriKind.Absolute, Target) OrElse
                    (Target.Scheme <> Uri.UriSchemeHttp AndAlso Target.Scheme <> Uri.UriSchemeHttps) OrElse
                    Target.Host = "" OrElse Target.UserInfo <> "" OrElse Target.Fragment <> "" OrElse
                    Address.Any(Function(c) Char.IsWhiteSpace(c) OrElse c = "{"c OrElse c = "}"c) Then
                    Throw New ArgumentException("请填写完整的 HTTP 或 HTTPS 更新检查链接，且不能包含用户名、密码、片段标记或占位符。")
                End If
                Return Address
            Case 3
                Return LauncherCnbTagsUrl & "?page_size=100"
            Case Else
                Throw New ArgumentException("未知的启动器更新检查源，请重新选择。")
        End Select
    End Function

    Friend Function ValidateLauncherUpdateCustomSource(Address As String) As String
        Try
            GetLauncherTagsApiUrl(2, Address)
            Return ""
        Catch ex As ArgumentException
            Return ex.Message
        End Try
    End Function

    Private Sub HintLauncherUpdateStatus(Message As String, Optional Type As HintType = HintType.Blue)
        If IsProgramEnding Then Return
        Hint(If(Settings.Get(Of Boolean)("SystemLauncherUpdateNotify"), "更新信息：" & Message, "更新检查已关闭"), Type)
    End Sub

    Public Function IsLauncherLatestRelease() As Boolean?
        SyncLock ReleaseLock
            Dim Comparison = CompareLauncherVersions(VersionBaseName, LatestReleaseTag)
            If Not Comparison.HasValue Then Return Nothing
            Return Comparison.Value >= 0
        End SyncLock
    End Function

    Friend Function GetLauncherUpdateChannel(CurrentVersion As String, IsReleaseBuild As Boolean) As String
        If IsReleaseBuild Then Return "release"
        Dim Channel = GetLauncherTagChannel(CurrentVersion)
        '本地未打标签的 Snapshot / Debug 构建默认使用快照通知通道。
        Return If(Channel Is Nothing OrElse Channel = "release", "snapshot", Channel)
    End Function

    Private Function GetLauncherTagChannel(Tag As String) As String
        If Not CompareLauncherVersions(Tag, Tag).HasValue Then Return Nothing
        Dim Version = Tag.Split("+"c)(0)
        Dim Dash = Version.IndexOf("-"c)
        If Dash < 0 Then Return "release"
        Return Version.Substring(Dash + 1).Split("."c)(0).ToLowerInvariant()
    End Function

    Friend Function FindLatestLauncherTag(Tags As JArray, Channel As String) As JObject
        Dim Latest As JObject = Nothing
        For Each Entry In Tags.OfType(Of JObject)()
            Dim Tag = Entry("name")?.ToString()
            Dim TagChannel = GetLauncherTagChannel(Tag)
            If TagChannel Is Nothing Then Continue For
            If TagChannel <> "release" AndAlso TagChannel <> Channel Then Continue For
            If Latest Is Nothing OrElse CompareLauncherVersions(Tag, Latest("name").ToString()).Value > 0 Then Latest = Entry
        Next
        Return Latest
    End Function

    '兼容项目的三段 / 四段数字版本；正式版高于同版本的预发布版，元数据不参与排序。
    Friend Function CompareLauncherVersions(LeftTag As String, RightTag As String) As Integer?
        Const Pattern As String = "^v?(\d+\.\d+\.\d+(?:\.\d+)?)(?:-([0-9A-Za-z]+(?:[.-][0-9A-Za-z]+)*))?(?:\+[0-9A-Za-z]+(?:[.-][0-9A-Za-z]+)*)?$"
        Dim LeftMatch = Regex.Match(If(LeftTag, ""), Pattern)
        Dim RightMatch = Regex.Match(If(RightTag, ""), Pattern)
        If Not LeftMatch.Success OrElse Not RightMatch.Success Then Return Nothing
        Dim LeftVersion As Version = Nothing, RightVersion As Version = Nothing
        Dim LeftNumber = LeftMatch.Groups(1).Value
        Dim RightNumber = RightMatch.Groups(1).Value
        If Not Version.TryParse(LeftNumber & If(LeftNumber.Split("."c).Length = 3, ".0", ""), LeftVersion) OrElse
           Not Version.TryParse(RightNumber & If(RightNumber.Split("."c).Length = 3, ".0", ""), RightVersion) Then Return Nothing
        Dim Result = LeftVersion.CompareTo(RightVersion)
        If Result <> 0 Then Return Result
        Dim LeftPre = LeftMatch.Groups(2).Value
        Dim RightPre = RightMatch.Groups(2).Value
        If LeftPre = RightPre Then Return 0
        If LeftPre = "" Then Return 1
        If RightPre = "" Then Return -1
        Dim LeftParts = LeftPre.Split("."c), RightParts = RightPre.Split("."c)
        For Index = 0 To Math.Min(LeftParts.Length, RightParts.Length) - 1
            Dim LeftNumeric = Regex.IsMatch(LeftParts(Index), "^\d+$")
            Dim RightNumeric = Regex.IsMatch(RightParts(Index), "^\d+$")
            If LeftNumeric AndAlso RightNumeric Then
                Dim L = LeftParts(Index).TrimStart("0"c), R = RightParts(Index).TrimStart("0"c)
                Result = L.Length.CompareTo(R.Length)
                If Result = 0 Then Result = String.CompareOrdinal(L, R)
            ElseIf LeftNumeric <> RightNumeric Then
                Result = If(LeftNumeric, -1, 1)
            Else
                Result = String.CompareOrdinal(LeftParts(Index), RightParts(Index))
            End If
            If Result <> 0 Then Return Result
        Next
        Return LeftParts.Length.CompareTo(RightParts.Length)
    End Function
End Module
