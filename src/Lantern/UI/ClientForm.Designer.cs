#nullable disable

namespace Lantern.UI;

partial class ClientForm
{
    /// <summary>Required designer variable.</summary>
    private System.ComponentModel.IContainer components = null;

    /// <summary>Clean up any resources being used.</summary>
    /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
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
        components = new System.ComponentModel.Container();
        btnLeave = new Button();
        toolTip = new ToolTip(components);
        pnlRoomActions.SuspendLayout();
        SuspendLayout();
        //
        // btnLeave
        //
        // A square with a mark in it, like the host's three next door: the rail is a narrow column, and a chip the
        // width of the word "Leave" was the last word on it. The words have not gone anywhere - they moved to the
        // AccessibleName, where a screen reader says them, and the tooltip, where a hovering pointer reads them - and
        // "Leave" is now the only language this button speaks, which is the language the window chose for itself.
        btnLeave.Margin = new Padding(0, 2, 0, 2);
        btnLeave.Name = "btnLeave";
        btnLeave.Size = new Size(26, 26);
        btnLeave.TabIndex = 0;

        btnLeave.FlatStyle = FlatStyle.Flat;
        btnLeave.ForeColor = Palette.OnDark;
        btnLeave.Text = string.Empty;
        btnLeave.AccessibleName = "Leave room";
        toolTip.SetToolTip(btnLeave, "Leave the current room");
        // Same as the host's room buttons: this one sits on the Midnight rail, so the visual style is not asked
        // to paint it.

        btnLeave.UseVisualStyleBackColor = false;
        btnLeave.Click += OnLeaveClick;
        //
        // ClientForm
        //
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(984, 569);
        MinimumSize = new Size(760, 460);
        Name = "ClientForm";
        Text = "Lantern - Client";
        pnlRoomActions.ResumeLayout(false);
        pnlRoomActions.PerformLayout();
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private Button btnLeave;
    private ToolTip toolTip;
}
