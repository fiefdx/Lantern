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
        ((System.ComponentModel.ISupportInitialize)picMark).BeginInit();
        pnlNickname.SuspendLayout();
        pnlHost.SuspendLayout();
        pnlJoin.SuspendLayout();
        statusStrip.SuspendLayout();
        SuspendLayout();
        // 
        // picMark
        // 
        picMark.BackColor = Color.Transparent;
        picMark.Location = new Point(24, 18);
        picMark.Name = "picMark";
        picMark.Size = new Size(58, 53);
        picMark.SizeMode = PictureBoxSizeMode.Zoom;
        picMark.TabIndex = 0;
        picMark.TabStop = false;
        // 
        // lblTitle
        // 
        lblTitle.AutoSize = true;
        lblTitle.Location = new Point(88, 18);
        lblTitle.Name = "lblTitle";
        lblTitle.Size = new Size(47, 15);
        lblTitle.TabIndex = 0;
        lblTitle.Text = "Lantern";
        // 
        // lblSubtitle
        // 
        lblSubtitle.AutoSize = true;
        lblSubtitle.Location = new Point(88, 56);
        lblSubtitle.Name = "lblSubtitle";
        lblSubtitle.Size = new Size(366, 15);
        lblSubtitle.TabIndex = 1;
        lblSubtitle.Text = " Close-range group chat over Bluetooth. One host, everyone nearby.";
        lblSubtitle.Click += lblSubtitle_Click;
        // 
        // lblNickname
        // 
        lblNickname.AutoSize = true;
        lblNickname.Location = new Point(24, 86);
        lblNickname.Name = "lblNickname";
        lblNickname.Size = new Size(86, 15);
        lblNickname.TabIndex = 2;
        lblNickname.Text = "Your nickname";
        // 
        // pnlNickname
        // 
        pnlNickname.BackColor = Color.FromArgb(255, 255, 255);
        pnlNickname.Controls.Add(txtNickname);
        pnlNickname.Location = new Point(24, 114);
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
        txtNickname.Size = new Size(278, 16);
        txtNickname.TabIndex = 0;
        // 
        // pnlHost
        // 
        pnlHost.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        pnlHost.BackColor = Color.FromArgb(255, 255, 255);
        pnlHost.Controls.Add(pnlHostMark);
        pnlHost.Controls.Add(lblHostHeading);
        pnlHost.Controls.Add(lblHostHint);
        pnlHost.Controls.Add(btnStartServer);
        pnlHost.Location = new Point(24, 162);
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
        lblHostHeading.Size = new Size(67, 15);
        lblHostHeading.TabIndex = 1;
        lblHostHeading.Text = "Host a chat";
        // 
        // lblHostHint
        // 
        lblHostHint.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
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
        pnlJoin.BackColor = Color.FromArgb(255, 255, 255);
        pnlJoin.Controls.Add(lblJoinHeading);
        pnlJoin.Controls.Add(lblServerList);
        pnlJoin.Controls.Add(btnScan);
        pnlJoin.Controls.Add(lstServers);
        pnlJoin.Controls.Add(btnJoin);
        pnlJoin.Location = new Point(24, 268);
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
        lblJoinHeading.Size = new Size(63, 15);
        lblJoinHeading.TabIndex = 0;
        lblJoinHeading.Text = "Join a chat";
        // 
        // lblServerList
        // 
        lblServerList.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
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
        // The word is the whole of the label, and the word is the state: 'Scan' until a look has been run,
        // 'Scan again' afterwards - EndScan puts the second word there. There is no picture on this button: a mark
        // beside the word made it read as a control of another kind.
        btnScan.Text = "Scan";
        toolTip.SetToolTip(btnScan, "Look for nearby Lantern chats again");
        btnScan.UseVisualStyleBackColor = true;
        btnScan.Click += BtnScan_Click;
        // 
        // lstServers
        // 
        lstServers.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        lstServers.BackColor = Color.FromArgb(255, 255, 255);
        lstServers.BorderStyle = BorderStyle.None;
        lstServers.DrawMode = DrawMode.OwnerDrawFixed;
        lstServers.FormattingEnabled = true;
        lstServers.IntegralHeight = false;
        lstServers.ItemHeight = 32;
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
        statusStrip.BackColor = Color.FromArgb(255, 255, 255);
        statusStrip.Items.AddRange(new ToolStripItem[] { lblStatus });
        statusStrip.Location = new Point(0, 530);
        statusStrip.Name = "statusStrip";
        statusStrip.Padding = new Padding(8, 0, 0, 0);
        statusStrip.Size = new Size(660, 22);
        statusStrip.SizingGrip = false;
        statusStrip.TabIndex = 6;
        // 
        // lblStatus
        // 
        // The mark is drawn at the size it is drawn at. A status item whose scaling is left to WinForms enlarges
        // its image to the strip's ImageScalingSize: measured, a seven-dot dot arrived as fourteen, which is what
        // made it bigger than the words it stands beside. (The size is corrected for this window's resolution in
        // StartupForm.ScaleStatusMark, because WinForms does not scale an image with the form.)
        lblStatus.Image = ToolIcons.Dot(5, Palette.StatusConnected);
        lblStatus.ImageAlign = ContentAlignment.MiddleLeft;
        lblStatus.ImageScaling = ToolStripItemImageScaling.None;
        lblStatus.Name = "lblStatus";
        lblStatus.Size = new Size(76, 17);
        lblStatus.Text = "Status: idle";
        // 
        // StartupForm
        // 
        AcceptButton = btnStartServer;
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        BackColor = Color.FromArgb(246, 247, 249);
        ClientSize = new Size(660, 552);
        Controls.Add(picMark);
        Controls.Add(lblTitle);
        Controls.Add(lblSubtitle);
        Controls.Add(lblNickname);
        Controls.Add(pnlNickname);
        Controls.Add(pnlHost);
        Controls.Add(pnlJoin);
        Controls.Add(statusStrip);
        Font = new Font("Segoe UI", 9F);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        MinimumSize = new Size(620, 520);
        Name = "StartupForm";
        StartPosition = FormStartPosition.CenterScreen;
        Text = "Lantern";
        ((System.ComponentModel.ISupportInitialize)picMark).EndInit();
        pnlNickname.ResumeLayout(false);
        pnlNickname.PerformLayout();
        pnlHost.ResumeLayout(false);
        pnlHost.PerformLayout();
        pnlJoin.ResumeLayout(false);
        pnlJoin.PerformLayout();
        statusStrip.ResumeLayout(false);
        statusStrip.PerformLayout();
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
