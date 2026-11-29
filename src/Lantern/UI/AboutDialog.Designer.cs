#nullable disable

namespace Lantern.UI;

partial class AboutDialog
{
    /// <summary>Required designer variable.</summary>
    private System.ComponentModel.IContainer components = null;

    /// <summary>Clean up any resources are to be released.</summary>
    /// <param name="disposing">true if managed resources are to be released; otherwise, false.</param>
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
    /// Required method for Designer support - do not modify
    /// the contents of this method with the code editor.
    /// </summary>
    private void InitializeComponent()
    {
        pnlFooter = new Panel();
        pnlFooterRule = new Panel();
        btnClose = new Button();
        picMark = new PictureBox();
        lblHeading = new Label();
        lblVersion = new Label();
        lblBody = new Label();
        pnlFooter.SuspendLayout();
        SuspendLayout();
        //
        // pnlFooter
        //
        // The same band the other questions keep their buttons in: a hairline, and the paper of the sheet under
        // it, so the words above read as the card. An About box has one thing to do with its footer, which is
        // get out of the way.
        pnlFooter.Controls.Add(pnlFooterRule);
        pnlFooter.Controls.Add(btnClose);
        pnlFooter.Dock = DockStyle.Bottom;
        pnlFooter.BackColor = Palette.Paper;
        pnlFooter.Location = new Point(0, 184);
        pnlFooter.Name = "pnlFooter";
        pnlFooter.Size = new Size(480, 56);
        pnlFooter.TabIndex = 4;
        //
        // pnlFooterRule
        //
        pnlFooterRule.BackColor = Palette.Hairline;
        pnlFooterRule.Dock = DockStyle.Top;
        pnlFooterRule.Location = new Point(0, 0);
        pnlFooterRule.Name = "pnlFooterRule";
        pnlFooterRule.Size = new Size(480, 1);
        pnlFooterRule.TabIndex = 0;
        //
        // btnClose
        //
        // Outlined rather than filled: nothing is being agreed to here and nothing is being undone, and a big blue
        // button on a box that only says who the program is would be the loudest thing on the screen.
        btnClose.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
        btnClose.DialogResult = DialogResult.Cancel;
        btnClose.Location = new Point(374, 13);
        btnClose.Name = "btnClose";
        btnClose.Size = new Size(86, 32);
        btnClose.TabIndex = 1;
        btnClose.Text = "Close";
        btnClose.TextAlign = ContentAlignment.MiddleCenter;
        btnClose.UseVisualStyleBackColor = false;
        //
        // picMark
        //
        // The lantern, at the size the box has room for it. What is put in here is decided in code, because the
        // artwork is a file beside the program that may not be there - see AboutDialog.ShowMark.
        picMark.Location = new Point(24, 22);
        picMark.Name = "picMark";
        picMark.Size = new Size(44, 44);
        picMark.SizeMode = PictureBoxSizeMode.Zoom;
        picMark.TabIndex = 0;
        picMark.TabStop = false;
        //
        // lblHeading
        //
        lblHeading.ForeColor = Palette.Heading;
        lblHeading.Location = new Point(80, 20);
        lblHeading.Name = "lblHeading";
        lblHeading.Size = new Size(376, 26);
        lblHeading.TabIndex = 1;
        lblHeading.TextAlign = ContentAlignment.MiddleLeft;
        //
        // lblVersion
        //
        // Said out loud, in the box, because this is the sentence a person reads to someone else when something is
        // not working - and because a build that does not say which build it is cannot be asked about.
        lblVersion.ForeColor = Palette.Body;
        lblVersion.Location = new Point(80, 48);
        lblVersion.Name = "lblVersion";
        lblVersion.Size = new Size(376, 20);
        lblVersion.TabIndex = 2;
        lblVersion.TextAlign = ContentAlignment.MiddleLeft;
        //
        // lblBody
        //
        lblBody.ForeColor = Palette.Body;
        lblBody.Location = new Point(80, 76);
        lblBody.Name = "lblBody";
        lblBody.Size = new Size(376, 100);
        lblBody.TabIndex = 3;
        lblBody.TextAlign = ContentAlignment.TopLeft;
        //
        // AboutDialog
        //
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        BackColor = Palette.Card;
        CancelButton = btnClose;
        ClientSize = new Size(480, 240);
        Controls.Add(lblBody);
        Controls.Add(lblVersion);
        Controls.Add(lblHeading);
        Controls.Add(picMark);
        Controls.Add(pnlFooter);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        MinimumSize = new Size(420, 240);
        Name = "AboutDialog";
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "About Lantern";
        pnlFooter.ResumeLayout(false);
        ResumeLayout(false);
    }

    #endregion

    private Panel pnlFooter;
    private Panel pnlFooterRule;
    private PictureBox picMark;
    private Label lblHeading;
    private Label lblVersion;
    private Label lblBody;
    private Button btnClose;
}
