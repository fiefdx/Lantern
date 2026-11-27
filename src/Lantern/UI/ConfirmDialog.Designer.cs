#nullable disable

namespace Lantern.UI;

partial class ConfirmDialog
{
    /// <summary>Required designer variable.</summary>
    private System.ComponentModel.IContainer components = null;

    /// <summary>Clean up any resources being used.</summary>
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
        btnOk = new Button();
        btnCancel = new Button();
        pnlBadge = new Panel();
        lblHeading = new Label();
        lblMessage = new Label();
        pnlFooter.SuspendLayout();
        SuspendLayout();
        //
        // pnlFooter
        //
        // The mockups keep the buttons in a band of their own, under a hairline: the question above, what you can
        // do about it below. Everything in here is the sheet's paper, so the body of the dialog reads as a card.
        pnlFooter.Controls.Add(pnlFooterRule);
        pnlFooter.Controls.Add(btnOk);
        pnlFooter.Controls.Add(btnCancel);
        pnlFooter.Dock = DockStyle.Bottom;
        pnlFooter.BackColor = Palette.Paper;
        pnlFooter.Location = new Point(0, 158);
        pnlFooter.Name = "pnlFooter";
        pnlFooter.Size = new Size(480, 56);
        pnlFooter.TabIndex = 3;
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
        // btnOk
        //
        btnOk.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
        btnOk.DialogResult = DialogResult.OK;
        btnOk.Location = new Point(352, 13);
        btnOk.Name = "btnOk";
        btnOk.Size = new Size(108, 32);
        btnOk.TabIndex = 1;
        btnOk.Text = "OK";
        btnOk.TextAlign = ContentAlignment.MiddleCenter;
        btnOk.UseVisualStyleBackColor = false;
        //
        // btnCancel
        //
        // Cancel is drawn second from the right, as the mockups draw it, and it is also the button Esc presses -
        // CancelButton is set on the form below, which is what makes the keyboard answer agree with the mouse.
        btnCancel.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
        btnCancel.DialogResult = DialogResult.Cancel;
        btnCancel.Location = new Point(256, 13);
        btnCancel.Name = "btnCancel";
        btnCancel.Size = new Size(86, 32);
        btnCancel.TabIndex = 2;
        btnCancel.Text = "Cancel";
        btnCancel.TextAlign = ContentAlignment.MiddleCenter;
        btnCancel.UseVisualStyleBackColor = false;
        //
        // pnlBadge
        //
        // The mark a destructive question wears. It is drawn rather than a picture, like everything else here, and
        // it is hidden for questions that are not warnings - see Present and DialogChrome.WarningBadge.
        pnlBadge.BackColor = Palette.Card;
        pnlBadge.Location = new Point(24, 22);
        pnlBadge.Name = "pnlBadge";
        pnlBadge.Size = new Size(44, 44);
        pnlBadge.TabIndex = 0;
        pnlBadge.Visible = false;
        pnlBadge.Paint += PnlBadge_Paint;
        //
        // lblHeading
        //
        // The question, in its own size. It used to live only in the title bar, where a person is not looking when
        // they decide.
        lblHeading.ForeColor = Palette.Heading;
        lblHeading.Location = new Point(80, 20);
        lblHeading.Name = "lblHeading";
        lblHeading.Size = new Size(376, 26);
        lblHeading.TabIndex = 1;
        lblHeading.TextAlign = ContentAlignment.MiddleLeft;
        //
        // lblMessage
        //
        lblMessage.ForeColor = Palette.Body;
        lblMessage.Location = new Point(80, 50);
        lblMessage.Name = "lblMessage";
        lblMessage.Size = new Size(376, 96);
        lblMessage.TabIndex = 2;
        lblMessage.TextAlign = ContentAlignment.TopLeft;
        //
        // ConfirmDialog
        //
        AcceptButton = btnOk;
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        BackColor = Palette.Card;
        CancelButton = btnCancel;
        ClientSize = new Size(480, 214);
        Controls.Add(lblMessage);
        Controls.Add(lblHeading);
        Controls.Add(pnlBadge);
        Controls.Add(pnlFooter);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        MinimumSize = new Size(420, 200);
        Name = "ConfirmDialog";
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "Confirm";
        pnlFooter.ResumeLayout(false);
        ResumeLayout(false);
    }

    #endregion

    private Panel pnlFooter;
    private Panel pnlFooterRule;
    private Panel pnlBadge;
    private Label lblHeading;
    private Label lblMessage;
    private Button btnOk;
    private Button btnCancel;
}
