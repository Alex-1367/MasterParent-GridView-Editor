' AUTO-GENERATED CLASS
' Table: restaurants
' Generated: 2025-08-14 21:16:22
Imports System.Collections.Generic

Public Class Restaurants

    Public Property RestaurantID As Integer
    Public Property TownID As Integer
    Public Property RestaurantName As String
    Public Property Description As String
    Public Property Phone As String
    Public Property Email As String
    Public Property CreatedAt As Nullable(Of DateTime)
    Public Property UpdatedAt As Nullable(Of DateTime)
    Public Property IsActive As Nullable(Of Boolean)

    Public Property TownsList As List(Of Towns)
End Class
