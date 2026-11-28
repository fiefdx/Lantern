#nullable disable

namespace Lantern.UI;

partial class NewRoomDialog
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
        lblHeading = new Label();
        lblPrompt = new Label();
        pnlField = new Panel();
        txtRoomName = new TextBox();
        lblHint = new Label();
        lblError = new Label();
        pnlFooter.SuspendLayout();
        pnlField.SuspendLayout();
        SuspendLayout();
        //
        // pnlFooter
        //
        pnlFooter.Controls.Add(pnlFooterRule);
        pnlFooter.Controls.Add(btnOk);
        pnlFooter.Controls.Add(btnCancel);
        pnlFooter.Dock = DockStyle.Bottom;
        pnlFooter.BackColor = Palette.Paper;
        pnlFooter.Location = new Point(0, 176);
        pnlFooter.Name = "pnlFooter";
        pnlFooter.Size = new Size(480, 56);
        pnlFooter.TabIndex = 6;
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
        // The OK button carries no DialogResult of its own - see the class note: a button that does lets the
        // framework hand the form an answer after the click handler has already refused one.
        btnOk.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
        btnOk.Location = new Point(352, 13);
        btnOk.Name = "btnOk";
        btnOk.Size = new Size(118, 32);
        btnOk.TabIndex = 7;
        btnOk.Text = "Create room";
        btnOk.TextAlign = ContentAlignment.MiddleCenter;
        btnOk.UseVisualStyleBackColor = false;
        btnOk.Click += BtnOk_Click;
        //
        // btnCancel
        //
        btnCancel.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
        btnCancel.DialogResult = DialogResult.Cancel;
        btnCancel.Location = new Point(256, 13);
        btnCancel.Name = "btnCancel";
        btnCancel.Size = new Size(86, 32);
        btnCancel.TabIndex = 8;
        btnCancel.Text = "Cancel";
        btnCancel.TextAlign = ContentAlignment.MiddleCenter;
        btnCancel.UseVisualStyleBackColor = false;
        //
        // lblHeading
        //
        lblHeading.ForeColor = Palette.Heading;
        lblHeading.Location = new Point(24, 18);
        lblHeading.Name = "lblHeading";
        lblHeading.Size = new Size(432, 26);
        lblHeading.TabIndex = 0;
        lblHeading.TextAlign = ContentAlignment.MiddleLeft;
        //
        // lblPrompt
        //
        // Above the field rather than beside it, which is what lets the field be as wide as the question.
        lblPrompt.ForeColor = Palette.Heading;
        lblPrompt.Location = new Point(24, 52);
        lblPrompt.Name = "lblPrompt";
        lblPrompt.Size = new Size(432, 18);
        lblPrompt.TabIndex = 1;
        lblPrompt.Text = "Room name";
        //
        // pnlField
        //
        // A text box cannot be given a coloured border, so the border is the panel underneath it: one pixel of the
        // primary colour all the way round the box, which is the blue edge the mockup draws.
        pnlField.BackColor = Palette.Primary;
        pnlField.Controls.Add(txtRoomName);
        pnlField.Padding = new Padding(1);
        pnlField.Location = new Point(24, 74);
        pnlField.Name = "pnlField";
        pnlField.Size = new Size(432, 28);
        pnlField.TabIndex = 2;
        //
        // txtRoomName
        //
        txtRoomName.BackColor = Palette.Card;
        txtRoomName.BorderStyle = BorderStyle.None;
        // The field holds one line, and the control that can be told where that line sits is the multiline edit:
        // its formatting rectangle (DialogChrome.CentreLine) is the only way a Windows text box will put a line in
        // the middle of a box taller than the line. AutoSize stays off so the height the layout sets is the height
        // the box keeps.
        txtRoomName.Multiline = true;
        txtRoomName.AutoSize = false;
        txtRoomName.Dock = DockStyle.Fill;
        txtRoomName.MaxLength = 24;
        txtRoomName.Margin = new Padding(0);
        txtRoomName.Name = "txtRoomName";
        txtRoomName.PlaceholderText = "e.g. Lab 204";
        txtRoomName.TabIndex = 0;
        txtRoomName.TextChanged += TxtRoomName_TextChanged;
        txtRoomName.KeyDown += TxtRoomName_KeyDown;
        //
        // lblHint
        //
        // What a room made here is for. The mockup prints it under the field in a light grey; it stays the body
        // ink here, because the sheet's quiet grey is only 3.1 against white and this is a sentence somebody has
        // to read.
        lblHint.ForeColor = Palette.Body;
        lblHint.Location = new Point(24, 112);
        lblHint.Name = "lblHint";
        lblHint.Size = new Size(432, 20);
        lblHint.TabIndex = 3;
        lblHint.Text = "Everyone connected will see this room in their list.";
        //
        // lblError
        //
        // The reason a name is refused, in the one warning ink the palette owns. It is words first: the colour only
        // points at them.
        lblError.ForeColor = Palette.Destructive;
        lblError.Location = new Point(24, 136);
        lblError.Name = "lblError";
        lblError.Size = new Size(432, 20);
        lblError.TabIndex = 4;
        lblError.Text = string.Empty;
        //
        // NewRoomDialog
        //
        AcceptButton = btnOk;
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        BackColor = Palette.Card;
        CancelButton = btnCancel;
        ClientSize = new Size(480, 232);
        Controls.Add(lblHeading);
        Controls.Add(lblPrompt);
        Controls.Add(pnlField);
        Controls.Add(lblHint);
        Controls.Add(lblError);
        Controls.Add(pnlFooter);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        MinimumSize = new Size(420, 210);
        Name = "NewRoomDialog";
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "New Room";
        pnlFooter.ResumeLayout(false);
        pnlField.ResumeLayout(false);
        pnlField.PerformLayout();
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private Panel pnlFooter;
    private Panel pnlFooterRule;
    private Panel pnlField;
    private Label lblHeading;
    private Label lblPrompt;
    private Label lblHint;
    private Label lblError;
    private TextBox txtRoomName;
    private Button btnOk;
    private Button btnCancel;
}
