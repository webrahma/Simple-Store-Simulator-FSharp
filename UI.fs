namespace SimpleStore


open System
open System.Drawing
open System.Drawing.Drawing2D
open System.Windows.Forms
open SimpleStore.Models
open SimpleStore.StoreLogic


/// Dark royal-purple Windows Forms UI for Royal Nile — Egyptian Boutique Store.
module UI =


    // =========================================================================
    // Dark Royal Purple Palette & Typography
    // =========================================================================
    let private colorBg = ColorTranslator.FromHtml("#0D0914")
    let private colorCard = ColorTranslator.FromHtml("#1B1329")
    let private colorCardBorder = ColorTranslator.FromHtml("#3B2A5C")
    let private colorGlow = ColorTranslator.FromHtml("#9333EA")
    let private colorPrimary = ColorTranslator.FromHtml("#7C3AED")
    let private colorPrimaryHover = ColorTranslator.FromHtml("#9333EA")
    let private colorHeaderStart = ColorTranslator.FromHtml("#3B0F7A")
    let private colorHeaderEnd = ColorTranslator.FromHtml("#1B1329")
    let private colorSecondaryBg = ColorTranslator.FromHtml("#2F2150")
    let private colorSecondaryHover = ColorTranslator.FromHtml("#43307A")
    let private colorAccent = ColorTranslator.FromHtml("#C084FC")
    let private colorAccentSoft = ColorTranslator.FromHtml("#E9D5FF")
    let private colorAltRow = ColorTranslator.FromHtml("#241936")
    let private colorText = ColorTranslator.FromHtml("#F8FAFC")
    let private colorTextMuted = ColorTranslator.FromHtml("#A78BFA")
    let private colorTextSecondary = ColorTranslator.FromHtml("#CBD5E1")
    let private colorPrice = ColorTranslator.FromHtml("#FCD34D")
    let private colorWarning = ColorTranslator.FromHtml("#FB923C")


    let private fontTitle = new Font("Segoe UI", 16.0f, FontStyle.Bold)
    let private fontSection = new Font("Segoe UI", 11.5f, FontStyle.Bold)
    let private fontBody = new Font("Segoe UI", 10.0f, FontStyle.Regular)
    let private fontBodyBold = new Font("Segoe UI", 10.0f, FontStyle.Bold)
    let private fontSmall = new Font("Segoe UI", 9.0f, FontStyle.Regular)
    let private fontTotal = new Font("Segoe UI", 13.5f, FontStyle.Bold)


    // =========================================================================
    // Graphics & Custom Buffered Controls (Glitch-Free Resizing)
    // =========================================================================


    /// Creates a GraphicsPath for a rounded rectangle with safe bounds.
    let private createRoundedRectPath (bounds: Rectangle) (radius: int) : GraphicsPath =
        let path = new GraphicsPath()
        let r = max 1 (min radius (min (bounds.Width / 2) (bounds.Height / 2)))
        let d = r * 2
        path.AddArc(bounds.X, bounds.Y, d, d, 180.0f, 90.0f)
        path.AddArc(bounds.Right - d, bounds.Y, d, d, 270.0f, 90.0f)
        path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0.0f, 90.0f)
        path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90.0f, 90.0f)
        path.CloseFigure()
        path


    /// Double-buffered Panel with anti-aliased rounded corners, optional purple glow,
    /// and clean redraw on resize/maximize.
    type private BufferedRoundedPanel(radius: int, fillColor: Color, borderColor: Color, withGlow: bool) as this =
        inherit Panel()

        let mutable border = borderColor


        do
            this.SetStyle(
                ControlStyles.AllPaintingInWmPaint
                ||| ControlStyles.UserPaint
                ||| ControlStyles.OptimizedDoubleBuffer
                ||| ControlStyles.ResizeRedraw,
                true
            )


            this.UpdateStyles()
            this.BackColor <- colorBg


        /// Changes the outline color, used to highlight focus.
        member _.BorderColor
            with set (value: Color) =
                border <- value
                this.Invalidate()


        override _.OnResize(e: EventArgs) =
            base.OnResize(e)
            this.Invalidate()


        override _.OnPaint(e: PaintEventArgs) =
            e.Graphics.SmoothingMode <- SmoothingMode.AntiAlias
            let inset = if withGlow then 3 else 0
            let cardW = max 10 (this.Width - 1 - 2 * inset)
            let cardH = max 10 (this.Height - 1 - 2 * inset)
            let cardRect = Rectangle(inset, inset, cardW, cardH)
            use cardPath = createRoundedRectPath cardRect radius


            if withGlow then
                // Stacked translucent strokes fade outwards like a soft glow.
                for width, alpha in [ 7.0f, 22; 4.0f, 45 ] do
                    use glowPen = new Pen(Color.FromArgb(alpha, colorGlow), width)
                    e.Graphics.DrawPath(glowPen, cardPath)


            use fillBrush = new SolidBrush(fillColor)
            use borderPen = new Pen(border, 1.0f)
            e.Graphics.FillPath(fillBrush, cardPath)
            e.Graphics.DrawPath(borderPen, cardPath)


    /// Double-buffered Panel with a smooth horizontal purple gradient and accent underline.
    type private BufferedGradientPanel(startColor: Color, endColor: Color) as this =
        inherit Panel()


        do
            this.SetStyle(
                ControlStyles.AllPaintingInWmPaint
                ||| ControlStyles.UserPaint
                ||| ControlStyles.OptimizedDoubleBuffer
                ||| ControlStyles.ResizeRedraw,
                true
            )


            this.UpdateStyles()


        override _.OnResize(e: EventArgs) =
            base.OnResize(e)
            this.Invalidate()


        override _.OnPaint(e: PaintEventArgs) =
            if this.Width > 0 && this.Height > 0 then
                let rect = Rectangle(0, 0, this.Width, this.Height)


                use brush =
                    new LinearGradientBrush(rect, startColor, endColor, LinearGradientMode.Horizontal)


                e.Graphics.FillRectangle(brush, rect)
                use accentPen = new Pen(colorPrimary, 2.0f)
                e.Graphics.DrawLine(accentPen, 0, this.Height - 1, this.Width, this.Height - 1)


    /// Applies rounded corners to a control and updates Region on resize.
    let private applyRoundedCorners (control: Control) (radius: int) =
        let updateRegion () =
            if control.Width > radius * 2 && control.Height > radius * 2 then
                use path =
                    createRoundedRectPath (Rectangle(0, 0, control.Width, control.Height)) radius


                control.Region <- new Region(path)


        control.SizeChanged.Add(fun _ -> updateRegion ())
        updateRegion ()


    /// Creates a flat, rounded-corner button with smooth hover transitions.
    let private createStyledButton
        (text: string)
        (bgColor: Color)
        (hoverColor: Color)
        (foreColor: Color)
        (borderColorOpt: Color option)
        (height: int)
        : Button =
        let btn = new Button()
        btn.Text <- text
        btn.Font <- fontBodyBold
        btn.BackColor <- bgColor
        btn.ForeColor <- foreColor
        btn.FlatStyle <- FlatStyle.Flat
        btn.FlatAppearance.BorderSize <- 0
        btn.FlatAppearance.MouseOverBackColor <- hoverColor
        btn.FlatAppearance.MouseDownBackColor <- hoverColor
        btn.Cursor <- Cursors.Hand
        btn.Height <- height
        btn.Margin <- Padding(0)
        btn.MouseEnter.Add(fun _ -> btn.BackColor <- hoverColor)
        btn.MouseLeave.Add(fun _ -> btn.BackColor <- bgColor)
        applyRoundedCorners btn 12


        btn.Paint.Add(fun e ->
            let outline =
                if btn.Focused then colorAccentSoft
                else defaultArg borderColorOpt btn.BackColor


            e.Graphics.SmoothingMode <- SmoothingMode.AntiAlias
            use path = createRoundedRectPath (Rectangle(0, 0, btn.Width - 1, btn.Height - 1)) 12
            use pen = new Pen(outline, 2.0f)
            e.Graphics.DrawPath(pen, path))


        btn


    /// Applies the dark purple styling to a DataGridView.
    let private styleDataGridView (grid: DataGridView) =
        grid.BackgroundColor <- colorCard
        grid.BorderStyle <- BorderStyle.None
        grid.CellBorderStyle <- DataGridViewCellBorderStyle.SingleHorizontal
        grid.GridColor <- colorSecondaryBg
        grid.EnableHeadersVisualStyles <- false
        grid.RowHeadersVisible <- false
        grid.SelectionMode <- DataGridViewSelectionMode.FullRowSelect
        grid.MultiSelect <- false
        grid.ReadOnly <- true
        grid.AllowUserToAddRows <- false
        grid.AllowUserToDeleteRows <- false
        grid.AllowUserToResizeRows <- false
        grid.AllowUserToResizeColumns <- false
        grid.ScrollBars <- ScrollBars.Vertical
        grid.AutoSizeColumnsMode <- DataGridViewAutoSizeColumnsMode.Fill
        grid.ColumnHeadersBorderStyle <- DataGridViewHeaderBorderStyle.None
        grid.ColumnHeadersHeightSizeMode <- DataGridViewColumnHeadersHeightSizeMode.DisableResizing
        grid.ColumnHeadersHeight <- 42


        grid.ColumnHeadersDefaultCellStyle.BackColor <- colorSecondaryBg
        grid.ColumnHeadersDefaultCellStyle.ForeColor <- colorAccentSoft
        grid.ColumnHeadersDefaultCellStyle.Font <- fontBodyBold
        grid.ColumnHeadersDefaultCellStyle.WrapMode <- DataGridViewTriState.False
        grid.ColumnHeadersDefaultCellStyle.Padding <- Padding(12, 0, 12, 0)
        grid.ColumnHeadersDefaultCellStyle.SelectionBackColor <- colorSecondaryBg


        grid.DefaultCellStyle.BackColor <- colorCard
        grid.DefaultCellStyle.ForeColor <- colorText
        grid.DefaultCellStyle.Font <- fontBody
        grid.DefaultCellStyle.SelectionBackColor <- colorSecondaryHover
        grid.DefaultCellStyle.SelectionForeColor <- colorText
        grid.DefaultCellStyle.Padding <- Padding(12, 8, 12, 8)


        // No ForeColor here: it would override the per-column price color.
        grid.AlternatingRowsDefaultCellStyle.BackColor <- colorAltRow


        // Row hover highlight; Color.Empty restores the inherited style.
        let paintRow (index: int) (color: Color) =
            if index >= 0 && index < grid.Rows.Count then
                grid.Rows.[index].DefaultCellStyle.BackColor <- color


        grid.CellMouseEnter.Add(fun e -> paintRow e.RowIndex colorSecondaryBg)
        grid.CellMouseLeave.Add(fun e -> paintRow e.RowIndex Color.Empty)


        grid.RowTemplate.Height <- 42


    // =========================================================================
    // Custom Modal Dialogs (View Cart & Checkout Receipt)
    // =========================================================================


    /// Builds the read-only line-item table shared by the cart and receipt dialogs.
    let private createSummaryGrid (summary: CartLineItem list) : DataGridView =
        let grid = new DataGridView(Dock = DockStyle.Fill)
        styleDataGridView grid


        let colName =
            new DataGridViewTextBoxColumn(HeaderText = "Product", FillWeight = 44.0f)


        let colQty = new DataGridViewTextBoxColumn(HeaderText = "Qty", FillWeight = 12.0f)


        let colUnit =
            new DataGridViewTextBoxColumn(HeaderText = "Unit Price", FillWeight = 22.0f)


        let colSub =
            new DataGridViewTextBoxColumn(HeaderText = "Subtotal", FillWeight = 22.0f)


        colQty.DefaultCellStyle.Alignment <- DataGridViewContentAlignment.MiddleCenter
        colUnit.DefaultCellStyle.Alignment <- DataGridViewContentAlignment.MiddleRight
        colSub.DefaultCellStyle.Alignment <- DataGridViewContentAlignment.MiddleRight
        colSub.DefaultCellStyle.ForeColor <- colorPrice
        colSub.DefaultCellStyle.Font <- fontBodyBold


        grid.Columns.AddRange([| colName :> DataGridViewColumn; colQty; colUnit; colSub |])


        summary
        |> List.iter (fun item ->
            grid.Rows.Add(item.Product.Name, item.Quantity, formatEgp item.Product.Price, formatEgp item.Subtotal)
            |> ignore)


        grid


    /// Themed replacement for MessageBox used by user notifications.
    let private showNotice (owner: Form) (title: string) (message: string) =
        use dialog = new Form()
        dialog.Text <- title
        dialog.ClientSize <- Size(440, 180)
        dialog.StartPosition <- FormStartPosition.CenterParent
        dialog.FormBorderStyle <- FormBorderStyle.FixedDialog
        dialog.MaximizeBox <- false
        dialog.MinimizeBox <- false
        dialog.BackColor <- colorBg
        dialog.Font <- fontBody
        dialog.Padding <- Padding(20, 16, 20, 16)


        let heading =
            new Label(Text = "\u26A0  " + title, Font = fontSection, ForeColor = colorWarning, Dock = DockStyle.Top, Height = 34)


        let text = new Label(Text = message, ForeColor = colorText, Dock = DockStyle.Fill)


        let okBtn =
            createStyledButton "OK" colorPrimary colorPrimaryHover colorText None 40


        okBtn.Dock <- DockStyle.Bottom
        okBtn.Click.Add(fun _ -> dialog.Close())
        dialog.AcceptButton <- okBtn
        dialog.CancelButton <- okBtn


        dialog.Controls.Add(text)
        dialog.Controls.Add(heading)
        dialog.Controls.Add(okBtn)
        dialog.ShowDialog(owner) |> ignore


    /// Displays a styled modal dialog summarizing grouped cart items and total in EGP.
    let private showViewCartDialog (owner: Form) (catalog: Map<string, Product>) (cart: Cart) =
        use dialog = new Form()
        dialog.Text <- "Royal Nile — Cart Summary"
        dialog.Size <- Size(620, 480)
        dialog.MinimumSize <- Size(560, 420)
        dialog.StartPosition <- FormStartPosition.CenterParent
        dialog.FormBorderStyle <- FormBorderStyle.FixedDialog
        dialog.MaximizeBox <- false
        dialog.MinimizeBox <- false
        dialog.BackColor <- colorBg
        dialog.Font <- fontBody


        let header = new BufferedGradientPanel(colorHeaderStart, colorHeaderEnd)
        header.Dock <- DockStyle.Top
        header.Height <- 60
        header.Padding <- Padding(22, 0, 22, 0)


        let title =
            new Label(
                Text = "Your Shopping Cart",
                Font = fontSection,
                ForeColor = Color.White,
                BackColor = Color.Transparent,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft
            )


        header.Controls.Add(title)


        let body = new Panel(Dock = DockStyle.Fill, Padding = Padding(20))
        let summaryCard = new BufferedRoundedPanel(14, colorCard, colorCardBorder, false)
        summaryCard.Dock <- DockStyle.Fill
        summaryCard.Padding <- Padding(14)


        let summary = getCartSummary catalog cart
        let total = calculateTotal catalog cart


        if List.isEmpty summary then
            let emptyLbl =
                new Label(
                    Text = "Your cart is empty — add some Egyptian treasures!",
                    Font = fontBody,
                    ForeColor = colorTextMuted,
                    BackColor = colorCard,
                    Dock = DockStyle.Fill,
                    TextAlign = ContentAlignment.MiddleCenter
                )


            summaryCard.Controls.Add(emptyLbl)
        else
            summaryCard.Controls.Add(createSummaryGrid summary)


        body.Controls.Add(summaryCard)


        let footer =
            new Panel(Dock = DockStyle.Bottom, Height = 72, BackColor = colorBg, Padding = Padding(20, 8, 20, 18))


        let totalLbl =
            new Label(
                Text = sprintf "Total (%d items):  %s" (cartItemCount cart) (formatEgp total),
                Font = fontTotal,
                ForeColor = colorAccentSoft,
                Dock = DockStyle.Left,
                AutoSize = true,
                TextAlign = ContentAlignment.MiddleLeft
            )


        let closeBtn =
            createStyledButton "Close" colorPrimary colorPrimaryHover Color.White None 42


        closeBtn.Width <- 124
        closeBtn.Dock <- DockStyle.Right
        closeBtn.Click.Add(fun _ -> dialog.Close())


        footer.Controls.Add(totalLbl)
        footer.Controls.Add(closeBtn)


        dialog.Controls.Add(body)
        dialog.Controls.Add(footer)
        dialog.Controls.Add(header)
        dialog.ShowDialog(owner) |> ignore


    /// Displays a styled boutique receipt modal for checkout.
    /// Returns true if the user chooses to complete the purchase and clear the cart.
    let private showCheckoutDialog (owner: Form) (catalog: Map<string, Product>) (cart: Cart) : bool =
        let mutable completed = false
        use dialog = new Form()
        dialog.Text <- "Royal Nile — Order Receipt"
        dialog.Size <- Size(620, 560)
        dialog.StartPosition <- FormStartPosition.CenterParent
        dialog.FormBorderStyle <- FormBorderStyle.FixedDialog
        dialog.MaximizeBox <- false
        dialog.MinimizeBox <- false
        dialog.BackColor <- colorBg
        dialog.Font <- fontBody


        let header = new BufferedGradientPanel(colorHeaderStart, colorHeaderEnd)
        header.Dock <- DockStyle.Top
        header.Height <- 68
        header.Padding <- Padding(22, 10, 22, 10)


        let title =
            new Label(
                Text = "Order Receipt & Checkout",
                UseMnemonic = false,
                Font = fontSection,
                ForeColor = Color.White,
                BackColor = Color.Transparent,
                Dock = DockStyle.Top,
                Height = 26
            )


        let sub =
            new Label(
                Text = sprintf "Royal Nile Egyptian Boutique  •  %s" (DateTime.Now.ToString("MMM dd, yyyy  h:mm tt")),
                Font = fontSmall,
                ForeColor = colorTextSecondary,
                BackColor = Color.Transparent,
                Dock = DockStyle.Bottom,
                Height = 20
            )


        header.Controls.Add(sub)
        header.Controls.Add(title)


        let receiptCard = new BufferedRoundedPanel(14, colorCard, colorCardBorder, false)
        receiptCard.Dock <- DockStyle.Fill
        receiptCard.Padding <- Padding(18)


        let summary = getCartSummary catalog cart
        let total = calculateTotal catalog cart


        let receiptList = createSummaryGrid summary


        let thankYouLbl =
            new Label(
                Text = "Shukran! Thank you for shopping with Royal Nile.",
                Font = fontSmall,
                ForeColor = colorTextMuted,
                BackColor = colorCard,
                Dock = DockStyle.Bottom,
                Height = 30,
                TextAlign = ContentAlignment.MiddleCenter
            )


        let totalBox =
            new BufferedRoundedPanel(10, colorSecondaryBg, colorCardBorder, false)


        totalBox.Dock <- DockStyle.Bottom
        totalBox.Height <- 52
        totalBox.Padding <- Padding(14, 0, 14, 0)
        totalBox.BackColor <- colorCard


        let totalLeft =
            new Label(
                Text = "Total Amount Due",
                Font = fontBodyBold,
                ForeColor = colorText,
                BackColor = Color.Transparent,
                Dock = DockStyle.Left,
                Width = 220,
                TextAlign = ContentAlignment.MiddleLeft
            )


        let totalRight =
            new Label(
                Text = formatEgp total,
                Font = fontTotal,
                ForeColor = colorAccentSoft,
                BackColor = Color.Transparent,
                Dock = DockStyle.Right,
                Width = 220,
                TextAlign = ContentAlignment.MiddleRight
            )


        totalBox.Controls.Add(totalLeft)
        totalBox.Controls.Add(totalRight)


        receiptCard.Controls.Add(receiptList)
        receiptCard.Controls.Add(thankYouLbl)
        receiptCard.Controls.Add(totalBox)


        let centerWrapper =
            new Panel(Dock = DockStyle.Fill, Padding = Padding(20, 18, 20, 10), BackColor = colorBg)


        centerWrapper.Controls.Add(receiptCard)


        let footer =
            new Panel(Dock = DockStyle.Bottom, Height = 70, BackColor = colorBg, Padding = Padding(20, 8, 20, 18))


        let keepBtn =
            createStyledButton "Keep Shopping" colorSecondaryBg colorSecondaryHover colorAccentSoft None 42


        keepBtn.Width <- 156
        keepBtn.Dock <- DockStyle.Left
        keepBtn.Click.Add(fun _ -> dialog.Close())


        let completeBtn =
            createStyledButton "Complete Purchase" colorPrimary colorPrimaryHover Color.White None 42


        completeBtn.Width <- 184
        completeBtn.Dock <- DockStyle.Right


        completeBtn.Click.Add(fun _ ->
            completed <- true
            dialog.Close())


        footer.Controls.Add(keepBtn)
        footer.Controls.Add(completeBtn)


        dialog.Controls.Add(centerWrapper)
        dialog.Controls.Add(footer)
        dialog.Controls.Add(header)
        dialog.ShowDialog(owner) |> ignore
        completed


    // =========================================================================
    // Main Application Form
    // =========================================================================


    /// Builds and returns the main Royal Nile Egyptian Boutique Store Form.
    let createMainForm () : Form =
        let catalog = initialCatalog


        // Single reference holding the current immutable Cart (`string list`).
        // All updates replace this reference with a newly returned `string list`.
        let mutable currentCart: Cart = emptyCart


        let form = new Form()
        form.Text <- "Royal Nile — Egyptian Boutique Store"
        form.Size <- Size(1180, 720)
        form.MinimumSize <- Size(1100, 680)
        form.StartPosition <- FormStartPosition.CenterScreen
        form.BackColor <- colorBg
        form.Font <- fontBody


        // ---------------------------------------------------------------------
        // Gradient Header Bar
        // ---------------------------------------------------------------------
        let headerBar = new BufferedGradientPanel(colorHeaderStart, colorHeaderEnd)
        headerBar.Dock <- DockStyle.Top
        headerBar.Height <- 86
        headerBar.Padding <- Padding(28, 14, 28, 14)


        let titleStack =
            new Panel(Dock = DockStyle.Left, Width = 680, BackColor = Color.Transparent)


        let storeTitle =
            new Label(
                Text = "Royal Nile — Egyptian Boutique Store",
                Font = fontTitle,
                ForeColor = Color.White,
                BackColor = Color.Transparent,
                Dock = DockStyle.Top,
                Height = 34,
                TextAlign = ContentAlignment.MiddleLeft
            )


        let storeSubtitle =
            new Label(
                Text = "Authentic Egyptian Craft & Essentials  •  F# Functional Store",
                UseMnemonic = false,
                Font = fontSmall,
                ForeColor = colorTextSecondary,
                BackColor = Color.Transparent,
                Dock = DockStyle.Bottom,
                Height = 22,
                TextAlign = ContentAlignment.MiddleLeft
            )


        titleStack.Controls.Add(storeSubtitle)
        titleStack.Controls.Add(storeTitle)


        let badgeHost =
            new Panel(
                Dock = DockStyle.Right,
                Width = 190,
                Padding = Padding(0, 10, 0, 10),
                BackColor = colorHeaderEnd
            )


        let cartBadge =
            new Label(
                Text = "\U0001F6CD  Cart: 0 items",
                Font = fontBodyBold,
                BackColor = colorSecondaryBg,
                ForeColor = colorAccentSoft,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter
            )


        applyRoundedCorners cartBadge 18
        badgeHost.Controls.Add(cartBadge)


        headerBar.Controls.Add(badgeHost)
        headerBar.Controls.Add(titleStack)


        // ---------------------------------------------------------------------
        // Main Two-Column Layout
        // ---------------------------------------------------------------------
        let mainLayout = new TableLayoutPanel()
        mainLayout.Dock <- DockStyle.Fill
        mainLayout.Padding <- Padding(24, 20, 24, 24)
        mainLayout.BackColor <- colorBg
        mainLayout.ColumnCount <- 3
        mainLayout.RowCount <- 1
        mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60.0f)) |> ignore
        mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 20.0f)) |> ignore
        mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40.0f)) |> ignore
        mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100.0f)) |> ignore


        // ---------------------------------------------------------------------
        // Left Panel: Product Catalog Card
        // ---------------------------------------------------------------------
        let catalogCard = new BufferedRoundedPanel(16, colorCard, colorCardBorder, true)
        catalogCard.Dock <- DockStyle.Fill
        catalogCard.Padding <- Padding(20, 18, 20, 20)


        let catalogHeader =
            new Panel(Dock = DockStyle.Top, Height = 32, BackColor = colorCard)


        let catalogTitle =
            new Label(
                Text = "Egyptian Product Catalog",
                Font = fontSection,
                ForeColor = colorText,
                BackColor = colorCard,
                Dock = DockStyle.Left,
                AutoSize = true,
                TextAlign = ContentAlignment.MiddleLeft
            )


        let catalogCountLbl =
            new Label(
                Text = sprintf "%d items available" catalog.Count,
                Font = fontSmall,
                ForeColor = colorTextMuted,
                BackColor = colorCard,
                Dock = DockStyle.Right,
                AutoSize = true,
                TextAlign = ContentAlignment.MiddleRight
            )


        catalogHeader.Controls.Add(catalogCountLbl)
        catalogHeader.Controls.Add(catalogTitle)


        // Live Search Bar (powered by functional Map.filter)
        let searchWrapper =
            new Panel(Dock = DockStyle.Top, Height = 52, Padding = Padding(0, 6, 0, 10), BackColor = colorCard)


        let searchBoxPanel =
            new BufferedRoundedPanel(10, colorAltRow, colorCardBorder, false)


        searchBoxPanel.Dock <- DockStyle.Fill
        searchBoxPanel.BackColor <- colorCard
        searchBoxPanel.Padding <- Padding(12, 7, 12, 6)


        let searchTextBox = new TextBox()
        searchTextBox.Dock <- DockStyle.Fill
        searchTextBox.BorderStyle <- BorderStyle.None
        searchTextBox.BackColor <- colorAltRow
        searchTextBox.ForeColor <- colorText
        searchTextBox.Font <- fontBody
        searchTextBox.PlaceholderText <- "Search Egyptian products..."
        searchBoxPanel.Controls.Add(searchTextBox)
        searchTextBox.GotFocus.Add(fun _ -> searchBoxPanel.BorderColor <- colorAccent)
        searchTextBox.LostFocus.Add(fun _ -> searchBoxPanel.BorderColor <- colorCardBorder)
        searchWrapper.Controls.Add(searchBoxPanel)


        // Product DataGridView
        let catalogGrid = new DataGridView(Dock = DockStyle.Fill)
        styleDataGridView catalogGrid


        let colProdName =
            new DataGridViewTextBoxColumn(HeaderText = "Product", FillWeight = 46.0f)


        let colProdPrice =
            new DataGridViewTextBoxColumn(HeaderText = "Price", FillWeight = 24.0f)


        let colProdDesc =
            new DataGridViewTextBoxColumn(HeaderText = "Description", FillWeight = 30.0f)


        colProdPrice.DefaultCellStyle.Alignment <- DataGridViewContentAlignment.MiddleRight
        colProdPrice.DefaultCellStyle.ForeColor <- colorPrice
        colProdPrice.DefaultCellStyle.Font <- fontBodyBold
        catalogGrid.Columns.AddRange([| colProdName :> DataGridViewColumn; colProdPrice; colProdDesc |])


        // Selected Product Preview + Add to Cart Button
        let catalogBottom =
            new Panel(Dock = DockStyle.Bottom, Height = 144, Padding = Padding(0, 12, 0, 0), BackColor = colorCard)


        let detailsBox = new BufferedRoundedPanel(12, colorAltRow, colorCardBorder, false)
        detailsBox.Dock <- DockStyle.Top
        detailsBox.Height <- 74
        detailsBox.BackColor <- colorCard
        detailsBox.Padding <- Padding(14, 10, 14, 10)


        let detailTitleLbl =
            new Label(
                Text = "Select a product to preview details",
                Font = fontBodyBold,
                ForeColor = colorText,
                BackColor = colorAltRow,
                Dock = DockStyle.Top,
                Height = 24,
                TextAlign = ContentAlignment.MiddleLeft
            )


        let detailDescLbl =
            new Label(
                Text = "",
                Font = fontSmall,
                ForeColor = colorTextMuted,
                BackColor = colorAltRow,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.TopLeft
            )


        detailsBox.Controls.Add(detailDescLbl)
        detailsBox.Controls.Add(detailTitleLbl)


        let addBtnHost =
            new Panel(Dock = DockStyle.Bottom, Height = 44, BackColor = colorCard)


        let addToCartBtn =
            createStyledButton "Add to Cart" colorPrimary colorPrimaryHover Color.White None 44


        addToCartBtn.Dock <- DockStyle.Fill
        addBtnHost.Controls.Add(addToCartBtn)


        catalogBottom.Controls.Add(addBtnHost)
        catalogBottom.Controls.Add(detailsBox)


        catalogCard.Controls.Add(catalogGrid)
        catalogCard.Controls.Add(catalogBottom)
        catalogCard.Controls.Add(searchWrapper)
        catalogCard.Controls.Add(catalogHeader)


        // ---------------------------------------------------------------------
        // Right Panel: Shopping Cart Card
        // ---------------------------------------------------------------------
        let cartCard = new BufferedRoundedPanel(16, colorCard, colorCardBorder, true)
        cartCard.Dock <- DockStyle.Fill
        cartCard.Padding <- Padding(20, 18, 20, 20)


        let cartHeader = new Panel(Dock = DockStyle.Top, Height = 36, BackColor = colorCard)


        let cartTitle =
            new Label(
                Text = "Shopping Cart",
                Font = fontSection,
                ForeColor = colorText,
                BackColor = colorCard,
                Dock = DockStyle.Left,
                AutoSize = true,
                TextAlign = ContentAlignment.MiddleLeft
            )


        let cartHintLbl =
            new Label(
                Text = "Select an item to remove",
                Font = fontSmall,
                ForeColor = colorTextMuted,
                BackColor = colorCard,
                Dock = DockStyle.Right,
                AutoSize = true,
                TextAlign = ContentAlignment.MiddleRight
            )


        cartHeader.Controls.Add(cartHintLbl)
        cartHeader.Controls.Add(cartTitle)


        // Cart Items Container (Owner-Drawn Mini-Cards + Friendly Empty State)
        let cartContentHost =
            new Panel(Dock = DockStyle.Fill, BackColor = colorCard, Padding = Padding(0, 4, 0, 4))


        let emptyCartLabel =
            new Label(
                Text = "Your cart is empty — add some Egyptian treasures!",
                Font = fontBody,
                ForeColor = colorTextMuted,
                BackColor = colorCard,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter
            )


        let cartListBox = new ListBox()
        cartListBox.Dock <- DockStyle.Fill
        cartListBox.BorderStyle <- BorderStyle.None
        cartListBox.BackColor <- colorCard
        cartListBox.ForeColor <- colorText
        cartListBox.Font <- fontBody
        cartListBox.DrawMode <- DrawMode.OwnerDrawFixed
        cartListBox.ItemHeight <- 48
        cartListBox.IntegralHeight <- false
        cartListBox.Visible <- false


        let mutable hoverIndex = -1


        let setHover (index: int) =
            if index <> hoverIndex then
                hoverIndex <- index
                cartListBox.Invalidate()


        cartListBox.MouseMove.Add(fun e -> setHover (cartListBox.IndexFromPoint(e.Location)))
        cartListBox.MouseLeave.Add(fun _ -> setHover -1)


        cartListBox.DrawItem.Add(fun e ->
            if e.Index >= 0 && e.Index < cartListBox.Items.Count then
                e.Graphics.SmoothingMode <- SmoothingMode.AntiAlias
                use outerBrush = new SolidBrush(colorCard)
                e.Graphics.FillRectangle(outerBrush, e.Bounds)


                let itemName = string cartListBox.Items.[e.Index]
                let isSelected = (e.State &&& DrawItemState.Selected) = DrawItemState.Selected


                let cardRect =
                    Rectangle(
                        e.Bounds.X + 2,
                        e.Bounds.Y + 3,
                        max 10 (e.Bounds.Width - 5),
                        max 10 (e.Bounds.Height - 7)
                    )


                let fillClr =
                    if isSelected then colorSecondaryHover
                    elif e.Index = hoverIndex then colorSecondaryBg
                    else colorAltRow


                let borderClr = if isSelected then colorAccent else colorCardBorder


                use path = createRoundedRectPath cardRect 10
                use bgBrush = new SolidBrush(fillClr)
                use pen = new Pen(borderClr, 1.0f)
                e.Graphics.FillPath(bgBrush, path)
                e.Graphics.DrawPath(pen, path)


                let priceText =
                    match Map.tryFind itemName catalog with
                    | Some p -> formatEgp p.Price
                    | None -> ""


                let nameRect =
                    Rectangle(cardRect.X + 12, cardRect.Y, max 20 (cardRect.Width - 132), cardRect.Height)


                let priceRect = Rectangle(cardRect.Right - 118, cardRect.Y, 106, cardRect.Height)


                TextRenderer.DrawText(
                    e.Graphics,
                    itemName,
                    fontBody,
                    nameRect,
                    colorText,
                    TextFormatFlags.Left
                    ||| TextFormatFlags.VerticalCenter
                    ||| TextFormatFlags.EndEllipsis
                )


                TextRenderer.DrawText(
                    e.Graphics,
                    priceText,
                    fontBodyBold,
                    priceRect,
                    colorPrice,
                    TextFormatFlags.Right ||| TextFormatFlags.VerticalCenter
                ))


        cartListBox.Resize.Add(fun _ -> cartListBox.Invalidate())


        cartContentHost.Controls.Add(cartListBox)
        cartContentHost.Controls.Add(emptyCartLabel)


        // Cart Footer: Total Banner + Cohesive Action Buttons
        let cartBottom =
            new Panel(Dock = DockStyle.Bottom, Height = 178, Padding = Padding(0, 12, 0, 0), BackColor = colorCard)


        let totalPanel =
            new BufferedRoundedPanel(12, colorSecondaryBg, colorCardBorder, false)


        totalPanel.Dock <- DockStyle.Top
        totalPanel.Height <- 54
        totalPanel.BackColor <- colorCard
        totalPanel.Padding <- Padding(16, 0, 16, 0)


        let totalTextLbl =
            new Label(
                Text = "Total Amount",
                Font = fontBodyBold,
                ForeColor = colorText,
                BackColor = Color.Transparent,
                Dock = DockStyle.Left,
                Height = 54,
                Width = 160,
                TextAlign = ContentAlignment.MiddleLeft
            )


        let totalAmountLbl =
            new Label(
                Text = "EGP 0.00",
                Font = fontTotal,
                ForeColor = colorAccentSoft,
                BackColor = Color.Transparent,
                Dock = DockStyle.Right,
                Height = 54,
                Width = 220,
                TextAlign = ContentAlignment.MiddleRight
            )


        totalPanel.Controls.Add(totalAmountLbl)
        totalPanel.Controls.Add(totalTextLbl)


        let actionRow =
            new TableLayoutPanel(
                Dock = DockStyle.Top,
                Height = 54,
                Padding = Padding(0, 10, 0, 0),
                BackColor = colorCard
            )


        actionRow.ColumnCount <- 3
        actionRow.RowCount <- 1
        actionRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50.0f)) |> ignore
        actionRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 10.0f)) |> ignore
        actionRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50.0f)) |> ignore


        let viewCartBtn =
            createStyledButton "View Cart" colorSecondaryBg colorSecondaryHover colorAccentSoft None 42


        viewCartBtn.Dock <- DockStyle.Fill


        let removeBtn =
            createStyledButton
                "Remove Selected"
                colorCard
                colorSecondaryHover
                colorAccentSoft
                (Some colorAccent)
                42


        removeBtn.Dock <- DockStyle.Fill


        actionRow.Controls.Add(viewCartBtn, 0, 0)
        actionRow.Controls.Add(removeBtn, 2, 0)


        let checkoutHost =
            new Panel(Dock = DockStyle.Bottom, Height = 44, BackColor = colorCard)


        let checkoutBtn =
            createStyledButton "Checkout" colorPrimary colorPrimaryHover Color.White None 44


        checkoutBtn.Dock <- DockStyle.Fill
        checkoutHost.Controls.Add(checkoutBtn)


        cartBottom.Controls.Add(checkoutHost)
        cartBottom.Controls.Add(actionRow)
        cartBottom.Controls.Add(totalPanel)


        cartCard.Controls.Add(cartContentHost)
        cartCard.Controls.Add(cartBottom)
        cartCard.Controls.Add(cartHeader)


        mainLayout.Controls.Add(catalogCard, 0, 0)
        mainLayout.Controls.Add(cartCard, 2, 0)


        form.Controls.Add(mainLayout)
        form.Controls.Add(headerBar)


        // ---------------------------------------------------------------------
        // UI State Synchronization & Event Handlers
        // ---------------------------------------------------------------------
        let updateSelectedProductPreview () =
            if catalogGrid.SelectedRows.Count > 0 then
                let row = catalogGrid.SelectedRows.[0]
                let name = string row.Cells.[0].Value


                match Map.tryFind name catalog with
                | Some product ->
                    detailTitleLbl.Text <- sprintf "%s  —  %s" product.Name (formatEgp product.Price)
                    detailDescLbl.Text <- product.Description
                | None -> ()
            else
                detailTitleLbl.Text <- "No matching products found"
                detailDescLbl.Text <- "Try a different search term to browse our Egyptian collection."


        let populateCatalogGrid (query: string) =
            let filteredItems = catalog |> filterCatalog query |> getCatalogList


            catalogGrid.Rows.Clear()


            filteredItems
            |> List.iter (fun product ->
                catalogGrid.Rows.Add(product.Name, formatEgp product.Price, product.Description)
                |> ignore)


            let totalCount = catalog.Count
            let shownCount = List.length filteredItems


            catalogCountLbl.Text <-
                if String.IsNullOrWhiteSpace(query) then
                    sprintf "%d items available" totalCount
                else
                    sprintf "%d of %d items" shownCount totalCount


            if catalogGrid.Rows.Count > 0 then
                catalogGrid.Rows.[0].Selected <- true


            updateSelectedProductPreview ()


        let refreshCartUI () =
            let isEmpty = List.isEmpty currentCart
            emptyCartLabel.Visible <- isEmpty
            cartListBox.Visible <- not isEmpty


            cartListBox.BeginUpdate()
            cartListBox.Items.Clear()
            currentCart |> List.iter (fun item -> cartListBox.Items.Add(item) |> ignore)
            cartListBox.EndUpdate()


            let count = cartItemCount currentCart
            let total = calculateTotal catalog currentCart


            cartBadge.Text <-
                if count = 1 then
                    "\U0001F6CD  Cart: 1 item"
                else
                    sprintf "\U0001F6CD  Cart: %d items" count


            totalAmountLbl.Text <- formatEgp total


        searchTextBox.TextChanged.Add(fun _ -> populateCatalogGrid searchTextBox.Text)


        catalogGrid.SelectionChanged.Add(fun _ -> updateSelectedProductPreview ())


        addToCartBtn.Click.Add(fun _ ->
            if catalogGrid.SelectedRows.Count > 0 then
                let selectedName = string catalogGrid.SelectedRows.[0].Cells.[0].Value
                currentCart <- addToCart catalog selectedName currentCart
                refreshCartUI ())


        removeBtn.Click.Add(fun _ ->
            if cartListBox.SelectedIndex >= 0 then
                let selectedName = string cartListBox.SelectedItem
                currentCart <- removeOneFromCart selectedName currentCart
                refreshCartUI ()
            else
                showNotice form "No Item Selected" "Please select an item in the shopping cart to remove.")


        viewCartBtn.Click.Add(fun _ -> showViewCartDialog form catalog currentCart)


        checkoutBtn.Click.Add(fun _ ->
            if List.isEmpty currentCart then
                showNotice form "Empty Cart" "Your cart is empty. Add an Egyptian product from the catalog before checking out!"
            else
                let completed = showCheckoutDialog form catalog currentCart


                if completed then
                    currentCart <- emptyCart
                    refreshCartUI ())


        form.Shown.Add(fun _ ->
            populateCatalogGrid ""
            refreshCartUI ())


        form



