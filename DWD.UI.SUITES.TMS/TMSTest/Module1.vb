Imports System
Imports System.Collections.Generic
Imports System.Net.Http
Imports System.Net.Http.Headers
Imports System.Text
Imports System.Threading.Tasks

Module Module1

    Sub Main()
        StaticApiConfig.BaseUrl = "https://api.granicus.example"
        StaticApiConfig.ApiKey = "YOUR_API_KEY"

        Dim emailRequest As New EmailMessageRequest With {
            .To = New List(Of String) From {
                "user1@domain.com",
                "user2@domain.com"
            },
            .Subject = "Test Email",
            .Body = "Hello from VB",
            .IsHtml = False
        }

        Dim emailResponse = StaticApiMessagingClient.SendEmailAsync(emailRequest).GetAwaiter().GetResult()
        Console.WriteLine($"Email Success: {emailResponse.Success}, MessageId: {emailResponse.MessageId}, Error: {emailResponse.Error}")

        Dim smsRequest As New SmsMessageRequest With {
            .PhoneNumbers = New List(Of String) From {
                "+15551234567",
                "+15559876543"
            },
            .Message = "Test SMS from VB"
        }

        Dim smsResponse = StaticApiMessagingClient.SendSmsAsync(smsRequest).GetAwaiter().GetResult()
        Console.WriteLine($"SMS Success: {smsResponse.Success}, MessageId: {smsResponse.MessageId}, Error: {smsResponse.Error}")

    End Sub

End Module

Public NotInheritable Class StaticApiConfig
    Public Shared Property BaseUrl As String = "https://api.granicus.example"
    Public Shared Property ApiKey As String = "YOUR_API_KEY"
End Class

Public Class EmailMessageRequest
    Public Property [To] As List(Of String)
    Public Property Subject As String
    Public Property Body As String
    Public Property IsHtml As Boolean
End Class

Public Class SmsMessageRequest
    Public Property PhoneNumbers As List(Of String)
    Public Property Message As String
End Class

Public Class MessageApiResponse
    Public Property Success As Boolean
    Public Property MessageId As String
    Public Property [Error] As String
    Public Property RawResponse As String
End Class

Public NotInheritable Class StaticApiMessagingClient
    Private Shared ReadOnly _httpClient As New HttpClient()

    Public Shared Async Function SendEmailAsync(request As EmailMessageRequest) As Task(Of MessageApiResponse)
        Return Await PostAsync("/messages/email", BuildEmailJson(request))
    End Function

    Public Shared Async Function SendSmsAsync(request As SmsMessageRequest) As Task(Of MessageApiResponse)
        Return Await PostAsync("/messages/sms", BuildSmsJson(request))
    End Function

    Private Shared Async Function PostAsync(endpoint As String, json As String) As Task(Of MessageApiResponse)
        Dim content As New StringContent(json, Encoding.UTF8, "application/json")

        _httpClient.BaseAddress = New Uri(StaticApiConfig.BaseUrl)
        _httpClient.DefaultRequestHeaders.Authorization = New AuthenticationHeaderValue("Bearer", StaticApiConfig.ApiKey)

        Dim response = Await _httpClient.PostAsync(endpoint, content)
        Dim body = Await response.Content.ReadAsStringAsync()

        Return New MessageApiResponse With {
            .Success = response.IsSuccessStatusCode,
            .MessageId = If(response.IsSuccessStatusCode, TryReadJsonValue(body, "messageId"), Nothing),
            .Error = If(response.IsSuccessStatusCode, Nothing, If(String.IsNullOrWhiteSpace(body), $"HTTP {(CInt(response.StatusCode))}", body)),
            .RawResponse = body
        }
    End Function

    Private Shared Function BuildEmailJson(request As EmailMessageRequest) As String
        Dim q = ChrW(34)
        Return "{" &
               q & "to" & q & ":" & BuildJsonStringArray(request.To) & "," &
               q & "subject" & q & ":" & q & EscapeJson(request.Subject) & q & "," &
               q & "body" & q & ":" & q & EscapeJson(request.Body) & q & "," &
               q & "isHtml" & q & ":" & request.IsHtml.ToString().ToLowerInvariant() &
               "}"
    End Function

    Private Shared Function BuildSmsJson(request As SmsMessageRequest) As String
        Dim q = ChrW(34)
        Return "{" &
               q & "phoneNumbers" & q & ":" & BuildJsonStringArray(request.PhoneNumbers) & "," &
               q & "message" & q & ":" & q & EscapeJson(request.Message) & q &
               "}"
    End Function

    Private Shared Function BuildJsonStringArray(values As IEnumerable(Of String)) As String
        Dim q = ChrW(34)
        If values Is Nothing Then
            Return "[]"
        End If

        Dim sb As New StringBuilder("[")
        Dim first As Boolean = True

        For Each value In values
            If Not first Then
                sb.Append(",")
            End If

            sb.Append(q)
            sb.Append(EscapeJson(value))
            sb.Append(q)
            first = False
        Next

        sb.Append("]")
        Return sb.ToString()
    End Function

    Private Shared Function EscapeJson(value As String) As String
        If value Is Nothing Then
            Return String.Empty
        End If

        Dim slash = ChrW(92).ToString()
        Dim quote = ChrW(34).ToString()
        Dim escaped = value.Replace(slash, slash & slash)
        escaped = escaped.Replace(quote, slash & quote)
        escaped = escaped.Replace(vbCrLf, "\n").Replace(vbCr, "\n").Replace(vbLf, "\n")
        Return escaped
    End Function

    Private Shared Function TryReadJsonValue(json As String, key As String) As String
        If String.IsNullOrWhiteSpace(json) Then
            Return Nothing
        End If

        Dim token = ChrW(34) & key & ChrW(34)
        Dim keyIndex = json.IndexOf(token, StringComparison.OrdinalIgnoreCase)
        If keyIndex < 0 Then
            Return Nothing
        End If

        Dim colonIndex = json.IndexOf(":"c, keyIndex + token.Length)
        If colonIndex < 0 Then
            Return Nothing
        End If

        Dim firstQuoteIndex = json.IndexOf(""""c, colonIndex + 1)
        If firstQuoteIndex < 0 Then
            Return Nothing
        End If

        Dim secondQuoteIndex = json.IndexOf(""""c, firstQuoteIndex + 1)
        If secondQuoteIndex <= firstQuoteIndex Then
            Return Nothing
        End If

        Return json.Substring(firstQuoteIndex + 1, secondQuoteIndex - firstQuoteIndex - 1)
    End Function
End Class
