' AUTO-GENERATED CLASS
' Table: authorizationmenu
' Generated: 2025-08-14 21:16:22
Imports System.Collections.Generic

Public Class Authorizationmenu

    Public Property MenuID As Integer
    Public Property ToLogin As Integer
    Public Property MenuItem As String
    Public Property SubmenuItem As String
    Public Property CreatedAt As Nullable(Of DateTime)
    Public Property UpdatedAt As Nullable(Of DateTime)
    Public Property IsActive As Nullable(Of Boolean)

    Public Property AuthorizationList As List(Of Authorization)
End Class
