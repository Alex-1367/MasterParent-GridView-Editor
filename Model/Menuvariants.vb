' AUTO-GENERATED CLASS
' Table: menuvariants
' Generated: 2025-08-14 21:16:22
Imports System.Collections.Generic

Public Class Menuvariants

    Public Property VariantID As Integer
    Public Property RestaurantID As Integer
    Public Property VariantName As String
    Public Property VariantNotes As String
    Public Property CreatedAt As Nullable(Of DateTime)
    Public Property UpdatedAt As Nullable(Of DateTime)
    Public Property IsActive As Nullable(Of Boolean)

    Public Property RestaurantsList As List(Of Restaurants)
End Class
