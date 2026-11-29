#nullable disable

namespace Lantern.UI;

partial class HostForm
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
        btnNew = new Button();
        btnRename = new Button();
        btnDelete = new Button();
        toolTip = new ToolTip(components);
        pnlRoomActions.SuspendLayout();
        SuspendLayout();
        //
        // btnNew
        //
        // A square with a mark in it, as the mockup draws it, rather than a chip the width of the word "New":
        // the rail is a narrow column with two of these in a row of it. The words did not go - they moved to the
        // AccessibleName, where a screen reader says them, and the tooltip, where a hovering pointer reads them.
        btnNew.Margin = new Padding(0, 2, 6, 2);
        btnNew.Name = "btnNew";
        btnNew.Size = new Size(26, 26);
        btnNew.TabIndex = 0;

        btnNew.FlatStyle = FlatStyle.Flat;
        btnNew.ForeColor = Palette.OnDark;
        btnNew.Text = string.Empty;
        btnNew.AccessibleName = "New room";
        toolTip.SetToolTip(btnNew, "Create a room (Ctrl+N)");

        // A button on a dark rail has to stop asking the visual style to paint itself, or its colour is set and
        // quietly ignored and it stays a pale chip on a dark column.
        btnNew.UseVisualStyleBackColor = false;
        btnNew.Click += OnNewRoomClick;
        //
        // btnRename
        //
        // The pencil, between the plus that makes a room and the bin that removes one - the three things a host
        // does to a room, in the order somebody reaches for them. The bin stays at the end of the row: putting the
        // pencil after it would stand a harmless mark beside a destructive one, in a strip three buttons wide.
        btnRename.Margin = new Padding(0, 2, 6, 2);
        btnRename.Name = "btnRename";
        btnRename.Size = new Size(26, 26);
        btnRename.TabIndex = 1;

        btnRename.FlatStyle = FlatStyle.Flat;
        btnRename.ForeColor = Palette.OnDark;
        btnRename.Text = string.Empty;
        btnRename.AccessibleName = "Rename room";
        toolTip.SetToolTip(btnRename, "Name the highlighted room something else");
        btnRename.UseVisualStyleBackColor = false;
        btnRename.Click += OnRenameRoomClick;
        //
        // btnDelete
        //
        // The bin, for the same reason as the plus. A plus and a bin are told apart at a glance in a rail this
        // narrow; two words of different lengths are not, and they push into the room list.
        btnDelete.Margin = new Padding(0, 2, 0, 2);
        btnDelete.Name = "btnDelete";
        btnDelete.Size = new Size(26, 26);
        btnDelete.TabIndex = 2;

        btnDelete.FlatStyle = FlatStyle.Flat;
        btnDelete.ForeColor = Palette.OnDark;
        btnDelete.Text = string.Empty;
        btnDelete.AccessibleName = "Delete room";
        toolTip.SetToolTip(btnDelete, "Delete the highlighted room (Ctrl+D)");
        btnDelete.UseVisualStyleBackColor = false;
        btnDelete.Click += OnDeleteRoomClick;
        //
        // HostForm
        //
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(984, 569);
        MinimumSize = new Size(760, 460);
        Name = "HostForm";
        Text = "Lantern - Host";
        pnlRoomActions.ResumeLayout(false);
        pnlRoomActions.PerformLayout();
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private Button btnNew;
    private Button btnRename;
    private Button btnDelete;
    private ToolTip toolTip;
}
