Imports Microsoft.Win32
Imports System.Net.Http
Imports System.Text.RegularExpressions

Public Class Form1
    Private Shared ReadOnly Http As New HttpClient() With {
        .Timeout = TimeSpan.FromSeconds(15)
    }

    Private Const KeyUrl As String = "https://forum.makemkv.com/forum/viewtopic.php?f=5&t=1053"
    Private Const MinKeyLength As Integer = 8
    Private Const MaxKeyLength As Integer = 512

    Private Async Sub Button1_Click(sender As Object, e As EventArgs) Handles Button1.Click
        Button1.Enabled = False
        TextBox1.Text = "Updating MakeMKV key..."

        Try
            Dim keyValue As String = Await FetchKeyAsync()
            Using key = Registry.CurrentUser.CreateSubKey("Software\MakeMKV", writable:=True)
                If key Is Nothing Then Throw New InvalidOperationException("Could not open the MakeMKV registry key.")
                key.SetValue("app_Key", keyValue, RegistryValueKind.String)
            End Using

            TextBox1.Text = "MakeMKV key updated!"
        Catch ex As Exception
            TextBox1.Text = "Key update failed."
            MessageBox.Show(ex.Message, "MakeMKV key update failed", MessageBoxButtons.OK, MessageBoxIcon.Error)
        Finally
            Button1.Enabled = True
        End Try
    End Sub

    Private Shared Async Function FetchKeyAsync() As Task(Of String)
        Using response = Await Http.GetAsync(KeyUrl)
            response.EnsureSuccessStatusCode()
            Dim html As String = Await response.Content.ReadAsStringAsync()
            Dim match As Match = Regex.Match(html, "<code\b[^>]*>(.*?)</code\s*>", RegexOptions.IgnoreCase Or RegexOptions.Singleline)
            If Not match.Success Then
                Throw New InvalidOperationException("The MakeMKV forum page did not contain a key block.")
            End If

            Dim keyValue As String = System.Net.WebUtility.HtmlDecode(match.Groups(1).Value).Trim()
            If keyValue.Length < MinKeyLength OrElse keyValue.Length > MaxKeyLength Then
                Throw New InvalidOperationException("The key on the MakeMKV forum page had an unexpected length.")
            End If
            If Regex.IsMatch(keyValue, "\s") Then
                Throw New InvalidOperationException("The key on the MakeMKV forum page contained unexpected whitespace.")
            End If

            Return keyValue
        End Using
    End Function

    Private Sub AboutToolStripMenuItem_Click(sender As Object, e As EventArgs) Handles AboutToolStripMenuItem.Click
        Form2.Show()
    End Sub
End Class
