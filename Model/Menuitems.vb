' AUTO-GENERATED CLASS
' Table: menuitems
' Generated: 2025-08-14 21:16:22
Imports System.Collections.Generic

Public Class Menuitems

    Public Property ItemID As Integer
    Public Property VariantID As Integer
    Public Property ItemNumber As Integer
    Public Property Description As String
    Public Property Price As Nullable(Of Decimal)
    Public Property CreatedAt As Nullable(Of DateTime)
    Public Property UpdatedAt As Nullable(Of DateTime)
    Public Property IsActive As Nullable(Of Boolean)

    Public Property MenuvariantsList As List(Of Menuvariants)
End Class
