#nullable disable

namespace Lantern.UI;

partial class StartupForm
{
    /// <summary>Required designer variable.</summary>
    private System.ComponentModel.IContainer components = null;

    /// <summary>Clean up any resources being used.</summary>
    /// <param name="disposing">true if managed resources are disposed; otherwise, false.</param>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            // A timer outliving the window it was started for ticks against a button that is no longer there.
            ticker?.Stop();
            ticker?.Dispose();
            ticker = null;

            if (components is not null)
            {
                components.Dispose();
            }
        }

        base.Dispose(disposing);
    }

    #region Windows Form Designer generated code

    /// <summary>
    /// Required method for Designer support - do not modify
    /// the contents of this method with the code editor.
    /// </summary>
    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();
        picMark = new PictureBox();
        lblTitle = new Label();
        lblSubtitle = new Label();
        lblNickname = new Label();
        pnlNickname = new Panel();
        txtNickname = new TextBox();
        pnlHost = new Panel();
        pnlHostMark = new Panel();
        lblHostHeading = new Label();
        lblHostHint = new Label();
        btnStartServer = new Button();
        pnlJoin = new Panel();
        lblJoinHeading = new Label();
        lblServerList = new Label();
        btnScan = new Button();
        lstServers = new ListBox();
        btnJoin = new Button();
        statusStrip = new StatusStrip();
        lblStatus = new ToolStripStatusLabel();
        toolTip = new ToolTip(components);
        SuspendLayout();
        //
        // picMark
        //
        picMark.BackColor = Color.Transparent;
        picMark.Location = new Point(20, 16);
        picMark.Name = "picMark";
        picMark.Size = new Size(46, 46);
        picMark.SizeMode = PictureBoxSizeMode.Zoom;
        picMark.TabStop = false;
        //
        // lblTitle
        //
        lblTitle.AutoSize = true;
        lblTitle.Location = new Point(78, 18);
        lblTitle.Name = "lblTitle";
        lblTitle.Size = new Size(63, 15);
        lblTitle.TabIndex = 0;
        lblTitle.Text = "Lantern";
        //
        // lblSubtitle
        //
        lblSubtitle.AutoSize = true;
        lblSubtitle.Location = new Point(78, 56);
        lblSubtitle.Name = "lblSubtitle";
        lblSubtitle.Size = new Size(360, 15);
        lblSubtitle.TabIndex = 1;
        lblSubtitle.Text = "Close-range group chat over Bluetooth. One host, everyone nearby.";
        //
        // lblNickname
        //
        lblNickname.AutoSize = true;
        lblNickname.Location = new Point(24, 86);
        lblNickname.Name = "lblNickname";
        lblNickname.Size = new Size(90, 15);
        lblNickname.TabIndex = 2;
        lblNickname.Text = "Your nickname";
        //
        // pnlNickname
        //
        pnlNickname.Location = new Point(24, 114);
        pnlNickname.BackColor = Palette.Card;
        pnlNickname.Name = "pnlNickname";
        pnlNickname.Size = new Size(300, 42);
        pnlNickname.TabIndex = 3;
        pnlNickname.Paint += Card_Paint;
        //
        // txtNickname
        //
        txtNickname.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        txtNickname.BorderStyle = BorderStyle.None;
        txtNickname.Location = new Point(11, 12);
        txtNickname.MaxLength = 16;
        txtNickname.Name = "txtNickname";
        txtNickname.Size = new Size(278, 23);
        txtNickname.TabIndex = 0;
        //
        // pnlHost
        //
        pnlHost.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        pnlHost.Location = new Point(24, 162);
        pnlHost.BackColor = Palette.Card;
        pnlHost.Name = "pnlHost";
        pnlHost.Size = new Size(612, 92);
        pnlHost.TabIndex = 4;
        pnlHost.Paint += Card_Paint;
        //
        // pnlHostMark
        //
        pnlHostMark.Location = new Point(14, 24);
        pnlHostMark.Name = "pnlHostMark";
        pnlHostMark.Size = new Size(44, 44);
        pnlHostMark.TabIndex = 0;
        pnlHostMark.Paint += HostMark_Paint;
        //
        // lblHostHeading
        //
        lblHostHeading.AutoSize = true;
        lblHostHeading.Location = new Point(70, 18);
        lblHostHeading.Name = "lblHostHeading";
        lblHostHeading.Size = new Size(80, 15);
        lblHostHeading.TabIndex = 1;
        lblHostHeading.Text = "Host a chat";
        //
        // lblHostHint
        //
        // The sentence is told how wide it may be rather than being as wide as its words happen to be. An AutoSize
        // label is a label that grows with the font Windows is drawing with, and the direction it grows is towards
        // the button beside it: with the label earlier in the card's child order, that is the label that wins and
        // the button that loses a piece of itself.
        lblHostHint.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        lblHostHint.AutoSize = false;
        lblHostHint.Location = new Point(70, 46);
        lblHostHint.Name = "lblHostHint";
        lblHostHint.Size = new Size(380, 20);
        lblHostHint.TabIndex = 2;
        lblHostHint.Text = "Start a server on this PC. Others nearby can scan for it and join.";
        //
        // btnStartServer
        //
        btnStartServer.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnStartServer.Location = new Point(468, 28);
        btnStartServer.Name = "btnStartServer";
        btnStartServer.Size = new Size(124, 36);
        btnStartServer.TabIndex = 3;
        btnStartServer.Text = "Start server";
        toolTip.SetToolTip(btnStartServer, "Start a Bluetooth chat server on this machine");
        btnStartServer.UseVisualStyleBackColor = true;
        btnStartServer.Click += BtnStartServer_Click;
        //
        // pnlJoin
        //
        pnlJoin.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        pnlJoin.Location = new Point(24, 268);
        pnlJoin.BackColor = Palette.Card;
        pnlJoin.Name = "pnlJoin";
        pnlJoin.Size = new Size(612, 252);
        pnlJoin.TabIndex = 5;
        pnlJoin.Paint += Card_Paint;
        //
        // lblJoinHeading
        //
        lblJoinHeading.AutoSize = true;
        lblJoinHeading.Location = new Point(14, 12);
        lblJoinHeading.Name = "lblJoinHeading";
        lblJoinHeading.Size = new Size(80, 15);
        lblJoinHeading.TabIndex = 0;
        lblJoinHeading.Text = "Join a chat";
        //
        // lblServerList
        //
        lblServerList.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        lblServerList.AutoSize = false;
        lblServerList.Location = new Point(14, 40);
        lblServerList.Name = "lblServerList";
        lblServerList.Size = new Size(440, 20);
        lblServerList.TabIndex = 1;
        lblServerList.Text = "no chats found nearby";
        //
        // btnScan
        //
        btnScan.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnScan.Location = new Point(468, 12);
        btnScan.Name = "btnScan";
        btnScan.Size = new Size(124, 36);
        btnScan.TabIndex = 2;
        btnScan.Text = "Scan again";
        toolTip.SetToolTip(btnScan, "Look for nearby Lantern chats again");
        btnScan.UseVisualStyleBackColor = true;
        btnScan.Click += BtnScan_Click;
        //
        // lstServers
        //
        lstServers.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        lstServers.BackColor = Palette.Card;
        lstServers.BorderStyle = BorderStyle.None;
        lstServers.DrawMode = DrawMode.OwnerDrawFixed;
        lstServers.FormattingEnabled = true;
        lstServers.IntegralHeight = false;
        lstServers.ItemHeight = 32;
        // The list ends above the button that joins the chat it is listing. It is anchored to the bottom of the
        // card as the button is - the list to grow, the button to stay by the bottom edge - so the gap between them
        // is kept at every window size only if it is there to begin with. It was not: the list's bottom was 10px
        // below the button's top, and the list was nearer the front, so the button's whole top edge, its rounded
        // corners included, was painted over.
        lstServers.Location = new Point(14, 66);
        lstServers.Name = "lstServers";
        lstServers.Size = new Size(584, 128);
        lstServers.TabIndex = 3;
        lstServers.DrawItem += LstServers_DrawItem;
        lstServers.SelectedIndexChanged += LstServers_SelectedIndexChanged;
        //
        // btnJoin
        //
        btnJoin.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
        btnJoin.Enabled = false;
        btnJoin.Location = new Point(468, 206);
        btnJoin.Name = "btnJoin";
        btnJoin.Size = new Size(124, 36);
        btnJoin.TabIndex = 4;
        btnJoin.Text = "Join";
        toolTip.SetToolTip(btnJoin, "Join the selected chat");
        btnJoin.UseVisualStyleBackColor = true;
        btnJoin.Click += BtnJoin_Click;
        //
        // statusStrip
        //
        statusStrip.BackColor = Palette.Card;
        // Everything in the strip stands eight dots in from its edge, as the rest of the window does; a status line
        // that starts at the frame itself looks like a caption on the window rather than part of it.
        statusStrip.Padding = new Padding(8, 0, 0, 0);
        statusStrip.Items.AddRange(new ToolStripItem[] { lblStatus });
        statusStrip.Location = new Point(0, 530);
        statusStrip.Name = "statusStrip";
        statusStrip.RenderMode = ToolStripRenderMode.System;
        statusStrip.SizingGrip = false;
        statusStrip.Size = new Size(660, 22);
        statusStrip.TabIndex = 6;
        //
        // lblStatus
        //
        // The mark is drawn at the size it is drawn at. A status item whose scaling is left to WinForms enlarges
        // its image to the strip's ImageScalingSize: measured, a seven-dot dot arrived as fourteen, which is what
        // made it bigger than the words it stands beside. (The size is corrected for this window's resolution in
        // StartupForm.ScaleStatusMark, because WinForms does not scale an image with the form.)
        lblStatus.Image = ToolIcons.Dot(5, Palette.StatusConnected);
        lblStatus.ImageScaling = ToolStripItemImageScaling.None;
        lblStatus.ImageAlign = ContentAlignment.MiddleLeft;
        lblStatus.Name = "lblStatus";
        lblStatus.Size = new Size(72, 17);
        lblStatus.Text = "Status: idle";
        //
        // pnlNickname.pnlNickname
        //
        pnlNickname.Controls.Add(txtNickname);
        //
        // pnlHost
        //
        pnlHost.Controls.Add(pnlHostMark);
        pnlHost.Controls.Add(lblHostHeading);
        pnlHost.Controls.Add(lblHostHint);
        pnlHost.Controls.Add(btnStartServer);
        //
        // pnlJoin
        //
        pnlJoin.Controls.Add(lblJoinHeading);
        pnlJoin.Controls.Add(lblServerList);
        pnlJoin.Controls.Add(btnScan);
        pnlJoin.Controls.Add(lstServers);
        pnlJoin.Controls.Add(btnJoin);
        //
        // StartupForm
        //
        AcceptButton = btnStartServer;
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        BackColor = Palette.Paper;
        ClientSize = new Size(660, 552);
        Controls.Add(picMark);
        Controls.Add(lblTitle);
        Controls.Add(lblSubtitle);
        Controls.Add(lblNickname);
        Controls.Add(pnlNickname);
        Controls.Add(pnlHost);
        Controls.Add(pnlJoin);
        Controls.Add(statusStrip);
        Font = new Font("Segoe UI", 9f, FontStyle.Regular, GraphicsUnit.Point);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        MinimumSize = new Size(620, 520);
        Name = "StartupForm";
        StartPosition = FormStartPosition.CenterScreen;
        Text = "Lantern";
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private PictureBox picMark;
    private Label lblTitle;
    private Label lblSubtitle;
    private Label lblNickname;
    private Panel pnlNickname;
    private TextBox txtNickname;
    private Panel pnlHost;
    private Panel pnlHostMark;
    private Label lblHostHeading;
    private Label lblHostHint;
    private Button btnStartServer;
    private Panel pnlJoin;
    private Label lblJoinHeading;
    private Label lblServerList;
    private Button btnScan;
    private ListBox lstServers;
    private Button btnJoin;
    private StatusStrip statusStrip;
    private ToolStripStatusLabel lblStatus;
    private ToolTip toolTip;
}
