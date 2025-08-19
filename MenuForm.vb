Imports System.Collections.Generic
Imports System.ComponentModel
Imports System.Diagnostics
Imports System.Drawing
Imports System.Linq
Imports System.Security.Policy
Imports System.Threading.Tasks
Imports System.Windows.Forms
Imports MySqlGenericRepository
Imports Traveller.My


Public Class MenuForm
    Public Property RestaurantId As Integer
    Private MenuVariantDB As GenericRepository(Of Menuvariants)
    Private MenuItemDB As GenericRepository(Of Menuitems)
    Private MenuViewDB As GenericRepository(Of Restaurantmenu)
    Dim RestaurantswithtownDB As GenericRepository(Of Restaurantswithtown)

    Private MenuVariantList As List(Of Menuvariants)
    Private MenuItemList As List(Of Menuitems)
    Private RestaurantMenuList As List(Of Restaurantmenu)

    Private DeletedVariants As New List(Of Menuvariants)
    Private DeletedItems As New List(Of Menuitems)
    Private NewVariants As New Dictionary(Of Menuvariants, RowTag)

    Private _isLoading As Boolean = True

    Public Sub New(restaurantId As Integer)
        Me.RestaurantId = restaurantId
        InitializeComponent()
    End Sub

    Private Async Sub MenuForm_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        _isLoading = True
        Dim splash As New SplashForm()
        Try
            splash.Show(Me)
            splash.UpdateProgress(0, "Loading menu data...")
            Application.DoEvents()
            dgvMenu.SuspendLayout()

            ' Initialize repositories
            MenuVariantDB = New GenericRepository(Of Menuvariants)(MySettings.Default.MySqlConnectionString,, "VariantID", {"CreatedAt", "UpdatedAt"})
            MenuItemDB = New GenericRepository(Of Menuitems)(MySettings.Default.MySqlConnectionString,, "ItemID", {"CreatedAt", "UpdatedAt"})
            MenuViewDB = New GenericRepository(Of Restaurantmenu)(MySettings.Default.MySqlConnectionString,, "ItemID", {"CreatedAt", "UpdatedAt"})
            RestaurantswithtownDB = New GenericRepository(Of Restaurantswithtown)(MySettings.Default.MySqlConnectionString,, "RestaurantID", {"CreatedAt", "UpdatedAt"})

            StatusLabel1.Text = $"{RestaurantswithtownDB.GetById(RestaurantId).RestaurantName} ({RestaurantswithtownDB.GetById(RestaurantId).TownName})"
            ToolStrip2.Refresh()
            splash.UpdateProgress(10, "Loading menu data...")

            ' Load data
            splash.UpdateProgress(30, "Loading menu variants...")
            MenuVariantList = Await MenuVariantDB.GetWhereAsync(Function(x) x.RestaurantID = RestaurantId)

            splash.UpdateProgress(60, "Loading menu items...")
            MenuItemList = Await MenuItemDB.GetWhereAsync(Function(x) MenuVariantList.Select(Function(v) v.VariantID).Contains(x.VariantID))

            splash.UpdateProgress(80, "Preparing display...")
            RestaurantMenuList = Await MenuViewDB.GetWhereAsync(Function(x) MenuVariantList.Select(Function(v) v.VariantID).Contains(x.VariantID))

            ' Configure grid
            ConfigureMenuGrid()
            InitializeContextMenu()

            splash.UpdateProgress(100, "Ready")
            Await Task.Delay(500)
            dgvMenu.ResumeLayout()
        Catch ex As Exception
            MessageBox.Show($"Error loading menu data: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
        Finally
            _isLoading = False
            splash.Close()
            splash.Dispose()
        End Try
    End Sub

    Private Sub ConfigureMenuGrid()
        dgvMenu.Rows.Clear()
        dgvMenu.Columns.Clear()

        ' Add standard columns for items
        dgvMenu.Columns.Add("ItemID", "Item ID")
        dgvMenu.Columns.Add("ItemNumber", "Item #")
        dgvMenu.Columns.Add("Description", "Description")
        dgvMenu.Columns.Add("Price", "Price")
        dgvMenu.Columns.Add("IsActive", "Active")

        ' Configure columns
        dgvMenu.Columns("ItemID").Visible = False
        dgvMenu.Columns("ItemNumber").Width = 60
        dgvMenu.Columns("Price").DefaultCellStyle.Format = "C2"
        dgvMenu.Columns("Price").DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight
        dgvMenu.Columns("IsActive").Width = 50

        ' Group by variant
        For Each menuVariant In MenuVariantList.OrderBy(Function(v) v.VariantName)
            AddVariantGroup(menuVariant)
        Next

        ' Configure grid appearance
        dgvMenu.AllowUserToAddRows = False
        dgvMenu.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        dgvMenu.EnableHeadersVisualStyles = False
        dgvMenu.ColumnHeadersDefaultCellStyle.BackColor = Color.LightGray

        ' Set default editability
        dgvMenu.EditMode = DataGridViewEditMode.EditOnKeystrokeOrF2
        dgvMenu.AllowUserToAddRows = False
        dgvMenu.AllowUserToDeleteRows = False

        ' Make specific columns editable
        dgvMenu.Columns("Description").ReadOnly = False
        dgvMenu.Columns("Price").ReadOnly = False
        dgvMenu.Columns("IsActive").ReadOnly = False

        ' Disable insert new row manually
        dgvMenu.AllowUserToAddRows = False

        ' Make room for the indicators
        dgvMenu.RowHeadersWidth = 100
        dgvMenu.RowHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleLeft
    End Sub

    Private Sub InitializeContextMenu()
        Dim addMenu = New ToolStripMenuItem("Add new Menu variant")
        addMenu.BackColor = Color.SteelBlue
        addMenu.ForeColor = Color.White
        AddHandler addMenu.Click, AddressOf AddNewMenuVariant
        ContextMenuStrip1.Items.Add(addMenu)
        Dim delMenu = New ToolStripMenuItem("Delete this Menu variant")
        delMenu.BackColor = Color.SteelBlue
        delMenu.ForeColor = Color.White
        AddHandler delMenu.Click, AddressOf DeleteMenuVariant
        ContextMenuStrip1.Items.Add(delMenu)
        Dim addItem = New ToolStripMenuItem("Add Menu Item")
        AddHandler addItem.Click, AddressOf AddMenuItem
        ContextMenuStrip1.Items.Add(addItem)
        Dim deleteItem = New ToolStripMenuItem("Delete Menu Item")
        AddHandler deleteItem.Click, AddressOf DeleteMenuItem
        ContextMenuStrip1.Items.Add(deleteItem)
        ' Assign to DataGridView
        dgvMenu.ContextMenuStrip = ContextMenuStrip1
    End Sub

    Private Sub AddVariantGroup(menuVariant As Menuvariants)
        ' Add variant header row
        Dim headerRowIndex = dgvMenu.Rows.Add()
        Dim headerRow = dgvMenu.Rows(headerRowIndex)

        ' Style as header (same as before)
        headerRow.DefaultCellStyle.BackColor = Color.SteelBlue
        headerRow.DefaultCellStyle.ForeColor = Color.White
        headerRow.DefaultCellStyle.Font = New Font(dgvMenu.Font, FontStyle.Bold)
        headerRow.Height = 30

        ' Set variant name in first cell (same as before)
        headerRow.Cells(1).Value = menuVariant.VariantName
        headerRow.Cells(1).Style.Font = New Font(dgvMenu.Font, FontStyle.Bold Or FontStyle.Underline)

        Dim HeaderID = Guid.NewGuid()
        ' Store variant data in tag (same as before)
        headerRow.Tag = New RowTag With {
        .TempID = HeaderID,
        .IsVariantHeader = True,
        .VariantId = menuVariant.VariantID,
        .VariantData = menuVariant
    }
        FormatRowHeaderTextFromTag(headerRow)

        ' Add notes row if exists (same as before)
        Dim notesRowIndex = dgvMenu.Rows.Add()
        Dim notesRow = dgvMenu.Rows(notesRowIndex)

        notesRow.DefaultCellStyle.BackColor = Color.LightSteelBlue
        notesRow.DefaultCellStyle.Font = New Font(dgvMenu.Font, FontStyle.Italic)
        notesRow.Height = 20
        notesRow.Cells(1).Value = menuVariant.VariantNotes
        notesRow.Cells(1).Style.WrapMode = DataGridViewTriState.True

        notesRow.Tag = New RowTag With {
        .IsVariantNotes = True,
        .VariantId = menuVariant.VariantID
    }
        FormatRowHeaderTextFromTag(notesRow)

        ' Add items for this variant (same as before)
        Dim items = MenuItemList.Where(Function(i) i.VariantID = menuVariant.VariantID).OrderBy(Function(i) i.ItemNumber)
        For Each item In items
            AddItemRow(item, HeaderID)
        Next

        ' Add empty row for spacing (same as before)
        dgvMenu.Rows.Add()
    End Sub

    Private Sub AddItemRow(item As Menuitems, Optional HeaderID As Guid = Nothing)
        Dim rowIndex = dgvMenu.Rows.Add()
        Dim row = dgvMenu.Rows(rowIndex)

        row.Cells("ItemID").Value = item.ItemID
        row.Cells("ItemNumber").Value = item.ItemNumber
        row.Cells("Description").Value = item.Description
        row.Cells("Price").Value = item.Price
        row.Cells("IsActive").Value = item.IsActive

        Dim ParentID As Guid
        If HeaderID = Guid.Empty Then
            ParentID = FindVariantIdAboveRow(rowIndex)
        Else
            ParentID = HeaderID
        End If

        row.Tag = New RowTag With {
            .ToParentID = ParentID,
            .IsItemRow = True,
            .VariantId = item.VariantID,
            .ItemData = item
        }
        FormatRowHeaderTextFromTag(row)
    End Sub

    Private Function FindVariantIdAboveRow(startRowIndex As Integer) As Guid
        ' Search upwards from the starting row
        For i = startRowIndex - 1 To 0 Step -1
            Dim row = dgvMenu.Rows(i)
            If row.Tag IsNot Nothing Then
                Dim tag = DirectCast(row.Tag, RowTag)
                If tag.IsVariantHeader Then
                    Return tag.TempID
                End If
            End If
        Next
        Return DirectCast(dgvMenu.Rows(0).Tag, RowTag).TempID 'fallback - to first row
    End Function

#Region "Protection"
    Private Sub dgvMenu_DataError(sender As Object, e As DataGridViewDataErrorEventArgs) Handles dgvMenu.DataError
        e.ThrowException = False
        MessageBox.Show($"Invalid data in {dgvMenu.Columns(e.ColumnIndex).HeaderText}",
                      "Data Error",
                      MessageBoxButtons.OK,
                      MessageBoxIcon.Warning)
    End Sub

    Private Sub dgvMenu_SelectionChanged(sender As Object, e As EventArgs) Handles dgvMenu.SelectionChanged
        If _isLoading Then Return
        If DirectCast(sender, DataGridView).SelectedRows.Count = 0 Then Return
        Dim CurrentRow As DataGridViewRow = DirectCast(sender, DataGridView).SelectedRows(0)
        If CurrentRow.Tag Is Nothing Then
            dgvMenu.ClearSelection()
            'ShowAutoCloseMessage(Me, $"Sorry, edit or insert data to this row {CurrentRow.Index} impossible", "info")
        End If
    End Sub

    Private Sub dgvMenu_CellBeginEdit(sender As Object, e As DataGridViewCellCancelEventArgs) Handles dgvMenu.CellBeginEdit
        Dim CurrentRow = dgvMenu.Rows(e.RowIndex)
        If CurrentRow.Tag Is Nothing Then
            e.Cancel = True
        End If
    End Sub
#End Region

#Region "Actions"

    Private Sub DeleteMenuVariant(sender As Object, e As EventArgs)
        If dgvMenu.SelectedRows.Count = 0 Then Return

        Dim selectedRow = dgvMenu.SelectedRows(0)
        If selectedRow.Tag Is Nothing Then Return

        Dim tag = DirectCast(selectedRow.Tag, RowTag)
        If Not tag.IsVariantHeader Then Return

        ' Confirm deletion
        If MessageBox.Show($"Delete entire '{tag.VariantData.VariantName}' menu variant and all its items?",
                     "Confirm Delete",
                     MessageBoxButtons.YesNo,
                     MessageBoxIcon.Warning) = DialogResult.No Then
            Return
        End If

        ' Mark variant and its items for deletion
        DeletedVariants.Add(tag.VariantData)

        ' Find all items for this variant
        Dim itemsToDelete = MenuItemList.Where(Function(i) i.VariantID = tag.VariantId).ToList()
        For Each item In itemsToDelete
            DeletedItems.Add(item)
            MenuItemList.Remove(item)
        Next

        ' Remove from variant list
        MenuVariantList.Remove(tag.VariantData)

        ' Remove all related rows from grid (header, notes, items)
        Dim rowsToRemove As New List(Of DataGridViewRow)
        For Each row As DataGridViewRow In dgvMenu.Rows
            Dim rowTag = TryCast(row.Tag, RowTag)
            If rowTag IsNot Nothing AndAlso rowTag.VariantId = tag.VariantId Then
                rowsToRemove.Add(row)
            End If
        Next

        ' Remove in reverse order to avoid index shifting
        For i = rowsToRemove.Count - 1 To 0 Step -1
            dgvMenu.Rows.Remove(rowsToRemove(i))
        Next
    End Sub

    Private Sub AddNewMenuVariant(sender As Object, e As EventArgs)
        _isLoading = True
        ' Prompt for menu variant name
        Dim variantName = InputBox("Enter name for new menu variant and after ';' noes about new menu variant", "New Menu Variant")
        If String.IsNullOrWhiteSpace(variantName) Then Return

        Dim UserAnswer = variantName.Split(";")
        Dim UserNotes As String = ""
        If UserAnswer.Length > 1 Then UserNotes = UserAnswer(1).Trim()

        Dim HeaderID = Guid.NewGuid()
        ' Create new variant
        Dim newVariant = New Menuvariants With {
        .RestaurantID = RestaurantId,
        .VariantName = UserAnswer(0).Trim(),
        .VariantNotes = UserNotes,
        .IsActive = True
    }
        ' Add to data list
        MenuVariantList.Add(newVariant)

        ' Create the two rows (header + notes) in the grid
        Dim headerRowIndex = dgvMenu.Rows.Add()
        Dim headerRow = dgvMenu.Rows(headerRowIndex)

        ' Style header row
        headerRow.DefaultCellStyle.BackColor = Color.SteelBlue
        headerRow.DefaultCellStyle.ForeColor = Color.White
        headerRow.DefaultCellStyle.Font = New Font(dgvMenu.Font, FontStyle.Bold)
        headerRow.Height = 30

        ' Set variant name in first cell
        headerRow.Cells(1).Value = newVariant.VariantName
        headerRow.Cells(1).Style.Font = New Font(dgvMenu.Font, FontStyle.Bold Or FontStyle.Underline)

        ' Store variant data in tag
        headerRow.Tag = New RowTag With {
        .TempID = HeaderID,
        .IsVariantHeader = True,
        .VariantId = newVariant.VariantID,
        .VariantData = newVariant
     }

        'track truly new variants (ID = 0)
        NewVariants.Add(newVariant, headerRow.Tag)

        ' Add notes row (empty by default)
        Dim notesRowIndex = dgvMenu.Rows.Add()
        Dim notesRow = dgvMenu.Rows(notesRowIndex)

        notesRow.DefaultCellStyle.BackColor = Color.LightSteelBlue
        notesRow.DefaultCellStyle.Font = New Font(dgvMenu.Font, FontStyle.Italic)
        notesRow.Height = 20
        notesRow.Cells(1).Value = UserNotes
        notesRow.Cells(1).Style.WrapMode = DataGridViewTriState.True

        notesRow.Tag = New RowTag With {
        .IsVariantNotes = True,
        .VariantId = newVariant.VariantID
    }

        ' Add empty spacer row
        dgvMenu.Rows.Add()

        ' Select the header row
        dgvMenu.ClearSelection()
        headerRow.Selected = True
        dgvMenu.FirstDisplayedScrollingRowIndex = headerRowIndex

        ' Auto-add a first empty item to the new variant
        AddMenuItem(sender, e, HeaderID)
        _isLoading = False
    End Sub

    Private Sub AddMenuItem(sender As Object, e As EventArgs, Optional HeaderID As Guid = Nothing)
        _isLoading = True
        If dgvMenu.SelectedRows.Count = 0 Then Return

        Dim selectedRow = dgvMenu.SelectedRows(0)
        If selectedRow.Tag Is Nothing Then
            ShowAutoCloseMessage(Me, $"Row {selectedRow.Index} has no mandatory tag", "Error")
            Return
        End If

        Dim tag = DirectCast(selectedRow.Tag, RowTag)
        Dim variantId As Integer

        ' Determine which variant we're adding to
        If tag.IsVariantHeader Then
            variantId = tag.VariantId
        ElseIf tag.IsItemRow Then
            variantId = tag.VariantId
        Else
            Return
        End If

        ' Create new menu item
        Dim newItem = New Menuitems With {
        .VariantID = variantId,
        .Description = "[New Item]",
        .Price = 0D,
        .IsActive = True
    }

        ' Set item number (next available)
        Dim maxItemNumber As Integer = 0
        If MenuItemList.Any(Function(i) i.VariantID = variantId) Then
            maxItemNumber = MenuItemList.Where(Function(i) i.VariantID = variantId).Max(Function(i) i.ItemNumber)
        End If
        newItem.ItemNumber = maxItemNumber + 1

        ' Add to data list
        MenuItemList.Add(newItem)

        ' Find where to insert in the grid
        Dim insertIndex = dgvMenu.Rows.IndexOf(selectedRow)

        ' If we clicked a variant header, find the first item after the notes row
        If tag.IsVariantHeader Then
            insertIndex += 1 ' Skip header
            While insertIndex < dgvMenu.Rows.Count
                Dim currentTag = TryCast(dgvMenu.Rows(insertIndex).Tag, RowTag)
                If currentTag Is Nothing OrElse Not currentTag.IsVariantNotes Then
                    Exit While
                End If
                insertIndex += 1
            End While
        Else
            insertIndex += 1 ' Insert after current item
        End If

        ' Create new row with editable cells
        Dim newRow As New DataGridViewRow()
        newRow.CreateCells(dgvMenu)

        ' Set cell values
        newRow.Cells(0).Value = newItem.ItemID
        newRow.Cells(1).Value = newItem.ItemNumber
        newRow.Cells(2).Value = newItem.Description
        newRow.Cells(3).Value = newItem.Price
        newRow.Cells(4).Value = newItem.IsActive

        ' Set editable properties for specific columns
        newRow.Cells(2).ReadOnly = False   ' Description
        newRow.Cells(3).ReadOnly = False   ' Price
        newRow.Cells(4).ReadOnly = False   ' IsActive

        Dim ParentID As Guid
        If HeaderID = Guid.Empty Then
            ParentID = FindVariantIdAboveRow(selectedRow.Index)
        Else
            ParentID = HeaderID
        End If

        newRow.Tag = New RowTag With {
        .ToParentID = ParentID,
        .IsItemRow = True,
        .VariantId = variantId,
        .ItemData = newItem
    }

        ' Insert the row
        dgvMenu.Rows.Insert(insertIndex, newRow)

        ' Select and scroll to the new row
        dgvMenu.ClearSelection()
        newRow.Selected = True
        dgvMenu.FirstDisplayedScrollingRowIndex = insertIndex

        ' Begin editing the description cell immediately
        dgvMenu.BeginEdit(True)
        dgvMenu.AllowUserToAddRows = False
        _isLoading = False
    End Sub

    Private Sub DeleteMenuItem(sender As Object, e As EventArgs)
        If dgvMenu.SelectedRows.Count = 0 Then Return

        Dim selectedRow = dgvMenu.SelectedRows(0)
        If selectedRow.Tag Is Nothing Then Return

        Dim tag = DirectCast(selectedRow.Tag, RowTag)

        ' Only allow deleting item rows
        If Not tag.IsItemRow Then Return

        ' Confirm deletion
        If MessageBox.Show($"Delete menu item '{tag.ItemData.Description}'?",
                      "Confirm Delete",
                      MessageBoxButtons.YesNo,
                      MessageBoxIcon.Question) = DialogResult.No Then
            Return
        End If

        ' Mark item for deletion (will be processed on save)
        DeletedItems.Add(tag.ItemData)

        ' Remove from the data list
        MenuItemList.Remove(tag.ItemData)

        ' Remove from grid
        dgvMenu.Rows.Remove(selectedRow)
    End Sub

    Private Async Sub btnSave_Click(sender As Object, e As EventArgs) Handles SaveButton.Click
        If _isLoading Then Return
        Dim splash As New SplashForm()
        Try

            splash.Show(Me)
            splash.UpdateProgress(0, "Saving changes...")
            Application.DoEvents()

            ' Process deletions first
            splash.UpdateProgress(10, "Processing deletions...")

            ' Delete items
            For Each item In DeletedItems
                Debug.WriteLine($"Deleting item {item.ItemID} - {item.Description}")
                ' Await MenuItemDB.DeleteAsync(item.ItemID)
            Next

            ' Delete variants
            For Each MenuRowTag In DeletedVariants
                Debug.WriteLine($"Deleting variant {MenuRowTag.VariantID} - {MenuRowTag.VariantName}")
                ' Await MenuVariantDB.DeleteAsync(MenuRowTag.VariantID)
            Next

            If DeletedVariants.Count > 0 Or DeletedItems.Count > 0 Then
                ShowAutoCloseMessage(Me,
                $"Deleted {DeletedVariants.Count} variants: [{String.Join(", ", DeletedVariants.Select(Function(v) v.VariantID))}] " &
                $"and {DeletedItems.Count} items: [{String.Join(", ", DeletedItems.Select(Function(i) i.ItemID))}]",
                "Info")
            End If

            DeletedItems.Clear()
            DeletedVariants.Clear()

            ' 1. FIRST PROCESS NEW MENU VARIANTS (PARENT RECORDS)
            splash.UpdateProgress(10, "Saving new menu variants...")
            Dim savedVariants As New List(Of Menuvariants)

            For Each kvp In NewVariants
                Dim newVariant = kvp.Key
                Dim rowTag = kvp.Value

                If newVariant.VariantID = 0 Then ' Only process truly new variants
                    Debug.WriteLine($"Saving NEW variant (TempID:{rowTag.TempID}): {newVariant.VariantName}")

                    ' Insert into database and get the real VariantID
                    Dim newVariantId = Await MenuVariantDB.InsertAndReturnIdAsync(newVariant)
                    newVariant.VariantID = newVariantId
                    Debug.WriteLine($"Saved as VariantID:{newVariantId}")

                    ' Update ALL related rows in grid (header, notes, items)
                    For Each row As DataGridViewRow In dgvMenu.Rows
                        Dim currentTag = TryCast(row.Tag, RowTag)
                        If currentTag IsNot Nothing AndAlso currentTag.VariantId = 0 AndAlso currentTag.TempID = rowTag.TempID Then
                            ' Update both the tag and the underlying data object
                            currentTag.VariantId = newVariantId
                            If currentTag.VariantData IsNot Nothing Then
                                currentTag.VariantData.VariantID = newVariantId
                            End If
                            If currentTag.ItemData IsNot Nothing Then
                                currentTag.ItemData.VariantID = newVariantId
                            End If
                        End If
                    Next

                    savedVariants.Add(newVariant)
                End If
            Next

            ' Add successfully saved variants to our in-memory list
            MenuVariantList.AddRange(savedVariants)
            NewVariants.Clear()

            ' 2. THEN PROCESS NEW MENU ITEMS (CHILD RECORDS)
            splash.UpdateProgress(20, "Saving new menu items...")
            Dim savedItems As New List(Of Menuitems)

            ' First collect all new items with their proposed numbers for debugging
            Debug.WriteLine("=== PROPOSED NEW ITEMS BEFORE SAVE ===")
            For Each row As DataGridViewRow In dgvMenu.Rows
                Dim tag = TryCast(row.Tag, RowTag)
                If tag IsNot Nothing AndAlso tag.IsItemRow AndAlso tag.ItemData IsNot Nothing AndAlso tag.ItemData.ItemID = 0 Then
                    Debug.WriteLine($"TempID:{tag.ToParentID}, VariantID:{tag.VariantId}, " &
                      $"ItemNumber:{tag.ItemData.ItemNumber}, Desc:'{tag.ItemData.Description}'")
                End If
            Next

            ' Now process the saves with proper item numbering
            For Each row As DataGridViewRow In dgvMenu.Rows
                Dim tag = TryCast(row.Tag, RowTag)
                If tag Is Nothing OrElse Not tag.IsItemRow OrElse tag.ItemData Is Nothing Then Continue For

                If tag.ItemData.ItemID = 0 Then ' Only process new items
                    Debug.WriteLine($"Processing NEW item (Temp Parent:{tag.ToParentID}): {tag.ItemData.Description}")

                    ' Find the parent variant in the grid using TempID
                    Dim parentVariantId As Integer = 0
                    Dim parentVariantName As String = "UNKNOWN"
                    Dim parentFound As Boolean = False
                    ' Proper null checking throughout
                    For Each parentRow As DataGridViewRow In dgvMenu.Rows
                        Dim parentTag = If(parentRow.Tag Is Nothing, Nothing, TryCast(parentRow.Tag, RowTag))
                        If parentTag IsNot Nothing AndAlso parentTag.IsVariantHeader Then
                            Dim compareTempID = If(parentTag.TempID = Guid.Empty, Guid.Empty, parentTag.TempID)
                            If compareTempID <> Guid.Empty AndAlso compareTempID = tag.ToParentID Then
                                parentVariantId = parentTag.VariantId
                                parentVariantName = If(parentTag.VariantData Is Nothing, "UNKNOWN", parentTag.VariantData.VariantName)
                                parentFound = True
                                Exit For
                            End If
                        End If
                    Next

                    If Not parentFound Then
                        Debug.WriteLine($"ERROR: Parent variant not found for TempID:{tag.ToParentID}")
                        ' Additional diagnostic - dump all variant headers
                        Debug.WriteLine("=== VARIANT HEADERS IN GRID ===")
                        For Each r As DataGridViewRow In dgvMenu.Rows
                            If r.Tag IsNot Nothing Then
                                Dim t = TryCast(r.Tag, RowTag)
                                If t IsNot Nothing AndAlso t.IsVariantHeader Then
                                    Debug.WriteLine($"- TempID:{IIf(t.TempID = Guid.Empty, "NULL", t.TempID.ToString())}, " &
                               $"VariantID:{t.VariantId}, Name:{IIf(t.VariantData Is Nothing, "NULL", t.VariantData.VariantName)}")
                                End If
                            End If
                        Next
                        Continue For
                    End If

                    ' Verify item number uniqueness for this variant
                    Dim proposedNumber = tag.ItemData.ItemNumber
                    Dim existingNumbers = MenuItemList.Where(Function(i) i.VariantID = parentVariantId AndAlso i.ItemID <> 0).Select(Function(i) i.ItemNumber).ToList()

                    ' And modify the renumbering logic:
                    If existingNumbers.Contains(proposedNumber) Then
                        Dim maxNumber = If(existingNumbers.Any(), existingNumbers.Max(), 0)
                        Dim newNumber = maxNumber + 1
                        Debug.WriteLine($"WARNING: ItemNumber {proposedNumber} exists in variant {parentVariantId}. Changing to {newNumber}")
                        tag.ItemData.ItemNumber = newNumber
                        row.Cells("ItemNumber").Value = newNumber
                    End If

                    ' Update the item with the real VariantID
                    tag.ItemData.VariantID = parentVariantId
                    tag.VariantId = parentVariantId

                    ' Save to database with full diagnostics
                    Debug.WriteLine($"Saving item for Variant {parentVariantId} ({parentVariantName}):")
                    Debug.WriteLine($"- Number: {tag.ItemData.ItemNumber}")
                    Debug.WriteLine($"- Desc: {tag.ItemData.Description}")
                    Debug.WriteLine($"- Price: {tag.ItemData.Price}")

                    Try
                        Dim newItemId = Await MenuItemDB.InsertAndReturnIdAsync(tag.ItemData)
                        tag.ItemData.ItemID = newItemId
                        row.Cells("ItemID").Value = newItemId
                        Debug.WriteLine($"Saved as ItemID:{newItemId}")

                        savedItems.Add(tag.ItemData)
                    Catch ex As Exception
                        Debug.WriteLine($"SAVE FAILED: {ex.Message}")
                        ' Log all existing items for this variant for debugging
                        Debug.WriteLine($"EXISTING ITEMS FOR VARIANT {parentVariantId}:")
                        For Each item In MenuItemList.Where(Function(i) i.VariantID = parentVariantId)
                            Debug.WriteLine($"- {item.ItemNumber}: {item.Description} (ID:{item.ItemID})")
                        Next
                        Throw ' Re-throw after logging
                    End Try
                End If
            Next

            ' Update in-memory lists
            MenuItemList.AddRange(savedItems)

            ' Final verification
            Debug.WriteLine("=== SAVED ITEMS VERIFICATION ===")
            For Each item In savedItems
                Debug.WriteLine($"VariantID:{item.VariantID}, ItemID:{item.ItemID}, Number:{item.ItemNumber}, Desc:'{item.Description}'")
            Next

            If NewVariants.Count > 0 Or savedItems.Count > 0 Then
                ShowAutoCloseMessage(Me,
                $"Added new variants: [{String.Join(", ", NewVariants.Keys.Select(Function(v) v.VariantID))}]" & vbCrLf &
                $"Added new items: [{String.Join(", ", savedItems.Select(Function(i) i.ItemID))}]",
                "Success")
            End If
            ' Clear change trackers
            NewVariants.Clear()

            splash.UpdateProgress(40, "refresh data...")
            Dim allDBItems = Await MenuViewDB.GetAllAsync()
            Debug.WriteLine($"allDBItems Loaded: {allDBItems.Count}")

            ' Refresh the view data
            RestaurantMenuList = allDBItems _
            .Where(Function(x) MenuVariantList _
                .Select(Function(v) v.VariantID) _
                .Contains(x.VariantID)) _
            .ToList()

            ' update procedures start
            splash.UpdateProgress(60, "update procedure start...")
            Dim updatedVariants As Integer = 0
            Dim updatedItems As Integer = 0
            Dim updatedVariantIDs As New List(Of Integer)
            Dim updatedItemsIDs As New List(Of Integer)

            ' read all data from DB
            Dim dbVariants = allDBItems _
            .GroupBy(Function(x) x.VariantID) _
            .Select(Function(g) New With {
                .VariantID = g.Key,
                .VariantName = g.First().VariantName,
                .VariantNotes = g.First().VariantNotes,
                .IsActive = g.First().IsActive
            }).ToList()

            Debug.WriteLine($"DB Variants Loaded: {dbVariants.Count}")

            Dim colItemIdIndex = dgvMenu.Columns("ItemID").Index
            Dim colNumberIndex = dgvMenu.Columns("ItemNumber").Index
            Dim colDescIndex = dgvMenu.Columns("Description").Index
            Dim colPriceIndex = dgvMenu.Columns("Price").Index
            Dim colActiveIndex = dgvMenu.Columns("IsActive").Index

            ' Check for modified VARIANTS
            For Each row As DataGridViewRow In dgvMenu.Rows
                Dim tag = TryCast(row.Tag, RowTag)
                If tag Is Nothing OrElse Not tag.IsVariantHeader Then Continue For

                ' Get current DB state
                Dim dbVariant = dbVariants.FirstOrDefault(Function(x) x.VariantID = tag.VariantId)
                If dbVariant Is Nothing Then Continue For

                ' Get current grid values
                Dim currentName = row.Cells(1).Value?.ToString()

                ' Find notes row (next row if it's a notes row for this variant)
                Dim currentNotes = String.Empty
                If row.Index + 1 < dgvMenu.Rows.Count Then
                    Dim nextTag = TryCast(dgvMenu.Rows(row.Index + 1).Tag, RowTag)
                    If nextTag IsNot Nothing AndAlso nextTag.IsVariantNotes AndAlso nextTag.VariantId = tag.VariantId Then
                        currentNotes = dgvMenu.Rows(row.Index + 1).Cells(1).Value?.ToString()
                    End If
                End If

                ' Compare with DB
                If dbVariant.VariantName <> currentName OrElse dbVariant.VariantNotes <> currentNotes Then

                    ' Update variant data
                    With tag.VariantData
                        .VariantName = currentName
                        .VariantNotes = currentNotes
                    End With

                    Await MenuVariantDB.UpdateAsync(tag.VariantData)
                    updatedVariants += 1
                    updatedVariantIDs.Add(tag.VariantId)
                    Debug.WriteLine($"Updated variant {tag.VariantId} from cell edits")
                End If
            Next
            splash.UpdateProgress(80, "update procedure start...")

            ' Check for modified ITEMS
            For Each row As DataGridViewRow In dgvMenu.Rows
                Dim tag = TryCast(row.Tag, RowTag)
                If tag Is Nothing OrElse Not tag.IsItemRow Then Continue For

                ' Get current DB state
                Dim dbItem = allDBItems.FirstOrDefault(Function(x) x.ItemID = tag.ItemData.ItemID)
                If dbItem Is Nothing Then Continue For

                ' Get current grid values
                Dim currentDesc = If(row.Cells(colDescIndex).Value?.ToString(), String.Empty)
                Dim currentPrice As Decimal
                Dim currentActive As Boolean
                Dim currentNumber As Integer

                ' Safely parse values
                Decimal.TryParse(If(row.Cells(colPriceIndex).Value?.ToString(), "0"), currentPrice)
                Boolean.TryParse(If(row.Cells(colActiveIndex).Value?.ToString(), "False"), currentActive)
                Integer.TryParse(If(row.Cells(colNumberIndex).Value?.ToString(), "0"), currentNumber)

                ' Compare with DB
                If dbItem.Description <> currentDesc OrElse
                    dbItem.Price <> currentPrice OrElse
                    dbItem.IsActive <> currentActive OrElse
                    dbItem.ItemNumber <> currentNumber Then

                    If tag Is Nothing Then
                        MsgBox($"ROW {row.Index}: TAG IS NULL - Cells: {row.Cells.Count}")
                        Continue For
                    End If

                    If tag.ItemData Is Nothing Then
                        MsgBox($"ROW {row.Index}: tag.IsItemRow=True BUT tag.ItemData=NULL - WTF?")
                        Continue For
                    End If

                    ' Update item data
                    With tag.ItemData
                        .Description = currentDesc
                        .Price = currentPrice
                        .IsActive = currentActive
                        .ItemNumber = currentNumber
                    End With

                    Await MenuItemDB.UpdateAsync(tag.ItemData)
                    updatedItems += 1
                    updatedItemsIDs.Add(tag.ItemData.ItemID)
                    Debug.WriteLine($"Updated item {tag.ItemData.ItemID} from cell edits")
                End If
            Next
            splash.UpdateProgress(90, "Update finished...")


            ' Summary of updates
            Debug.WriteLine($"Update Summary - Variants: {updatedVariants}, Items: {updatedItems}")
            If updatedVariantIDs.Count > 0 Then
                Debug.WriteLine($"Updated Variant IDs: {String.Join(", ", updatedVariantIDs)}")
            End If
            If updatedItemsIDs.Count > 0 Then
                Debug.WriteLine($"Updated Item IDs: {String.Join(", ", updatedItemsIDs)}")
            End If
            If updatedVariants = 0 AndAlso updatedItems = 0 Then
                Debug.WriteLine("No updates were required")
            End If
            If updatedItemsIDs.Count > 0 Or updatedVariantIDs.Count > 0 Then
                ShowAutoCloseMessage(Me,
                $"Updated variants: [{String.Join(", ", updatedVariantIDs)}]" & vbCrLf &
                $"Updated items: [{String.Join(", ", updatedItemsIDs)}]",
                "Success")
            End If

            splash.UpdateProgress(100, "Save complete!")
            Await Task.Delay(500)
        Catch ex As Exception
            MessageBox.Show($"Error saving menu: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
        Finally
            splash.Close()
            splash.Dispose()
        End Try
    End Sub

    Private Async Sub RefreshButton_Click(sender As Object, e As EventArgs) Handles RefreshButton.Click
        Dim splash As New SplashForm()
        Try
            splash.Show(Me)
            splash.UpdateProgress(0, "Loading menu data...")
            Application.DoEvents()
            dgvMenu.SuspendLayout()

            splash.UpdateProgress(30, "Loading menu variants...")
            MenuVariantList = Await MenuVariantDB.GetWhereAsync(Function(x) x.RestaurantID = RestaurantId)

            splash.UpdateProgress(60, "Loading menu items...")
            MenuItemList = Await MenuItemDB.GetWhereAsync(Function(x) MenuVariantList.Select(Function(v) v.VariantID).Contains(x.VariantID))

            splash.UpdateProgress(80, "Preparing display...")
            RestaurantMenuList = Await MenuViewDB.GetWhereAsync(Function(x) MenuVariantList.Select(Function(v) v.VariantID).Contains(x.VariantID))

            splash.UpdateProgress(100, "Ready")
            Await Task.Delay(500)
            dgvMenu.ResumeLayout()
        Catch ex As Exception
            MessageBox.Show($"Error loading menu data: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
        Finally
            _isLoading = False
            splash.Close()
            splash.Dispose()
        End Try
    End Sub


    Private Function FindVariantByTempId(tempId As Guid) As Menuvariants
        ' Search for the variant header with matching TempID
        For Each row As DataGridViewRow In dgvMenu.Rows
            If row.Tag IsNot Nothing Then
                Dim tag = DirectCast(row.Tag, RowTag)
                If tag.IsVariantHeader AndAlso tag.TempID = tempId Then
                    Return tag.VariantData
                End If
            End If
        Next
        Return Nothing
    End Function


#End Region

#Region "Row indicator"
    Sub FormatRowHeaderTextFromTag(row As DataGridViewRow)
        Static inProgress As Boolean
        If inProgress Then Return
        inProgress = True

        Try
            Dim tag = TryCast(row.Tag, RowTag)
            If tag Is Nothing Then
                row.HeaderCell.Value = ""
                Return
            End If

            Dim variantId As String

            If tag.VariantId = 0 Then
                variantId = "*"
            ElseIf tag.VariantId > 0 Then
                variantId = tag.VariantId.ToString()
            End If

            If tag.IsVariantHeader Then
                row.HeaderCell.Value = $"{variantId}:*"
            ElseIf tag.IsItemRow Then
                Dim itemId As String
                If tag.ItemData Is Nothing Then
                    itemId = "-"
                ElseIf tag.ItemData.ItemID = 0 Then
                    itemId = "*"
                Else
                    itemId = tag.ItemData.ItemID.ToString()
                End If
                row.HeaderCell.Value = $"{variantId}:{itemId}"
            Else
                row.HeaderCell.Value = ""
            End If
        Finally
            inProgress = False
        End Try
    End Sub

    Private Sub dgvMenu_CellValueChanged(sender As Object, e As DataGridViewCellEventArgs) Handles dgvMenu.CellValueChanged
        If e.RowIndex < 0 OrElse e.RowIndex >= dgvMenu.Rows.Count Then Return
        If e.ColumnIndex = dgvMenu.Columns(1).Index Then ' Only update on key columns
            FormatRowHeaderTextFromTag(dgvMenu.Rows(e.RowIndex))
        End If
    End Sub


#End Region
End Class

Class RowTag
    Public Property IsVariantHeader As Boolean
    Public Property IsVariantNotes As Boolean
    Public Property IsItemRow As Boolean
    Public Property VariantId As Integer 'to be honest this is trouble, need to store variantID to one place, but sorry I have no time to rewrite 20 code fragments
    Public Property VariantData As Menuvariants
    Public Property ItemData As Menuitems
    Public Property TempID As Guid
    Public Property ToParentID As Guid

End Class