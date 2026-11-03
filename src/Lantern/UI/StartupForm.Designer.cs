
#nullable disable

namespace Lantern.UI;

partial class StartupForm
{
    /// <summary>Required designer variable.</summary>
    private System.ComponentModel.IContainer components = null;

    /// <summary>Clean up resources being used.</summary>
    /// <param name="disposing">True if managed resources should be disposed.</param>
    protected override void Dispose(bool disposing)
    {
        if (disposing && components is not null)
        {
            components.Dispose();
        }

        base.Dispose(disposing);
    }

    #region Windows Form Designer generated code

    /// <summary>
    /// Required method for Designer support.
    /// Do not modify the contents using the code editor.
    /// </summary>
    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();
        lblNickname = new Label();
        txtNickname = new TextBox();
        lblHostHint = new Label();
        btnStartServer = new CapsuleButton();
        lblServerList = new Label();
        lstServers = new ListBox();
        btnScan = new CapsuleButton();
        btnJoin = new CapsuleButton();
        statusStrip = new StatusStrip();
        lblStatus = new ToolStripStatusLabel();
        toolTip = new ToolTip(components);
        statusStrip.SuspendLayout();
        SuspendLayout();
        // 
        // lblNickname
        // 
        lblNickname.AutoSize = true;
        lblNickname.Location = new Point(14, 24);
        lblNickname.Name = "lblNickname";
        lblNickname.Size = new Size(78, 20);
        lblNickname.TabIndex = 0;
        lblNickname.Text = "Nickname:";
        // 
        // txtNickname
        // 
        txtNickname.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        txtNickname.BackColor = Color.LightSteelBlue;
        txtNickname.Location = new Point(119, 20);
        txtNickname.Margin = new Padding(3, 4, 3, 4);
        txtNickname.MaxLength = 16;
        txtNickname.Name = "txtNickname";
        txtNickname.PlaceholderText = "Enter Nickname";
        txtNickname.Size = new Size(406, 27);
        txtNickname.TabIndex = 1;
        // 
        // lblHostHint
        // 
        lblHostHint.AutoSize = true;
        lblHostHint.ForeColor = SystemColors.GrayText;
        lblHostHint.Location = new Point(119, 59);
        lblHostHint.Name = "lblHostHint";
        lblHostHint.Size = new Size(306, 20);
        lblHostHint.TabIndex = 2;
        lblHostHint.Text = "Host a chat: this machine becomes the server";
        // 
        // btnStartServer
        // 
        btnStartServer.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnStartServer.BackColor = Color.RoyalBlue;
        btnStartServer.FlatStyle = FlatStyle.Flat;
        btnStartServer.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        btnStartServer.ForeColor = Color.White;
        btnStartServer.Location = new Point(544, 52);
        btnStartServer.Margin = new Padding(3, 4, 3, 4);
        btnStartServer.Name = "btnStartServer";
        btnStartServer.Size = new Size(151, 35);
        btnStartServer.TabIndex = 3;
        btnStartServer.Text = "Start a Server";
        toolTip.SetToolTip(btnStartServer, "Start a Bluetooth chat server on this machine");
        btnStartServer.UseVisualStyleBackColor = false;
        btnStartServer.Click += BtnStartServer_Click;
        // 
        // lblServerList
        // 
        lblServerList.AutoSize = true;
        lblServerList.Location = new Point(14, 109);
        lblServerList.Name = "lblServerList";
        lblServerList.Size = new Size(76, 20);
        lblServerList.TabIndex = 4;
        lblServerList.Text = "Server list:";
        // 
        // lstServers
        // 
        lstServers.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        lstServers.FormattingEnabled = true;
        lstServers.Location = new Point(14, 136);
        lstServers.Margin = new Padding(3, 4, 3, 4);
        lstServers.Name = "lstServers";
        lstServers.Size = new Size(511, 364);
        lstServers.TabIndex = 5;
        lstServers.SelectedIndexChanged += LstServers_SelectedIndexChanged;
        // 
        // btnScan
        // 
        btnScan.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnScan.BackColor = Color.RoyalBlue;
        btnScan.FlatStyle = FlatStyle.Flat;
        btnScan.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        btnScan.ForeColor = Color.White;
        btnScan.Location = new Point(544, 136);
        btnScan.Margin = new Padding(3, 4, 3, 4);
        btnScan.Name = "btnScan";
        btnScan.Size = new Size(151, 35);
        btnScan.TabIndex = 6;
        btnScan.Text = "Scan";
        toolTip.SetToolTip(btnScan, "Scan for nearby chat servers");
        btnScan.UseVisualStyleBackColor = false;
        btnScan.Click += BtnScan_Click;
        // 
        // btnJoin
        // 
        btnJoin.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnJoin.BackColor = Color.RoyalBlue;
        btnJoin.Enabled = false;
        btnJoin.FlatStyle = FlatStyle.Flat;
        btnJoin.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        btnJoin.ForeColor = Color.White;
        btnJoin.Location = new Point(544, 179);
        btnJoin.Margin = new Padding(3, 4, 3, 4);
        btnJoin.Name = "btnJoin";
        btnJoin.Size = new Size(151, 35);
        btnJoin.TabIndex = 7;
        btnJoin.Text = "Join";
        toolTip.SetToolTip(btnJoin, "Join the selected server");
        btnJoin.UseVisualStyleBackColor = false;
        btnJoin.Click += BtnJoin_Click;
        // 
        // statusStrip
        // 
        statusStrip.ImageScalingSize = new Size(20, 20);
        statusStrip.Items.AddRange(new ToolStripItem[] { lblStatus });
        statusStrip.Location = new Point(0, 562);
        statusStrip.Name = "statusStrip";
        statusStrip.Padding = new Padding(1, 0, 16, 0);
        statusStrip.Size = new Size(709, 26);
        statusStrip.TabIndex = 8;
        // 
        // lblStatus
        // 
        lblStatus.Name = "lblStatus";
        lblStatus.Size = new Size(81, 20);
        lblStatus.Text = "Status: idle";
        // 
        // StartupForm
        // 
        AcceptButton = btnStartServer;
        AutoScaleDimensions = new SizeF(8F, 20F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(709, 588);
        Controls.Add(lblNickname);
        Controls.Add(txtNickname);
        Controls.Add(lblHostHint);
        Controls.Add(btnStartServer);
        Controls.Add(lblServerList);
        Controls.Add(lstServers);
        Controls.Add(btnScan);
        Controls.Add(btnJoin);
        Controls.Add(statusStrip);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        Margin = new Padding(3, 4, 3, 4);
        MaximizeBox = false;
        MinimumSize = new Size(592, 491);
        Name = "StartupForm";
        StartPosition = FormStartPosition.CenterScreen;
        Text = "Lantern";
        statusStrip.ResumeLayout(false);
        statusStrip.PerformLayout();
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private Label lblNickname;
    private TextBox txtNickname;
    private Label lblHostHint;

    // Custom capsule button declarations
    private CapsuleButton btnStartServer;

    private Label lblServerList;
    private ListBox lstServers;

    private CapsuleButton btnScan;
    private CapsuleButton btnJoin;

    private StatusStrip statusStrip;
    private ToolStripStatusLabel lblStatus;
    private ToolTip toolTip;
}
