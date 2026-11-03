
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Text;
using System.Windows.Forms;

namespace Lantern.UI
{
    // Create a custom button that inherits from the standard Button class
    public class CapsuleButton : Button
    {
        // Constructor: Sets the default appearance of the capsule button
        public CapsuleButton()
        {
            // Remove the default Windows button styling
            FlatStyle = FlatStyle.Flat;

            // Remove the button's default border
            FlatAppearance.BorderSize = 0;

            // Set the background colour to Royal Blue
            BackColor = Color.RoyalBlue;

            // Set the text colour to white
            ForeColor = Color.White;

            // Set the default width and height of the button
            Size = new Size(150, 50);

            // Set the font style and size
            Font = new Font("Segoe UI", 10, FontStyle.Bold);
        }

        // Override OnResize to update the button's shape when its size changes
        protected override void OnResize(EventArgs e)
        {
            // Call the original Button resize method
            base.OnResize(e);

            // Create a GraphicsPath to define the capsule shape
            GraphicsPath path = new GraphicsPath();

            // Use the button's height as the diameter of the rounded ends
            int radius = Height;

            // Draw the left curved end of the button
            path.AddArc(0, 0, radius, Height, 90, 180);

            // Draw the right curved end of the button
            path.AddArc(Width - radius, 0, radius, Height, 270, 180);

            // Connect the two curved ends to complete the shape
            path.CloseFigure();

            // Apply the capsule shape to the button
            Region = new Region(path);
        }

        // Override OnPaint to customize how the button is drawn
        protected override void OnPaint(PaintEventArgs e)
        {
            // Enable anti-aliasing to make the curved edges smooth
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

            // Create a brush using the button's background colour
            using (SolidBrush brush = new SolidBrush(BackColor))
            {
                // Fill the capsule shape with the background colour
                e.Graphics.FillPath(brush, CreateCapsulePath());
            }

            // Draw the button's text and position it at the centre
            TextRenderer.DrawText(
                e.Graphics,
                Text,
                Font,
                ClientRectangle,
                ForeColor,
                TextFormatFlags.HorizontalCenter |
                TextFormatFlags.VerticalCenter
            );
        }

        // Method responsible for creating the capsule-shaped outline
        private GraphicsPath CreateCapsulePath()
        {
            // Create a new GraphicsPath object
            GraphicsPath path = new GraphicsPath();

            // Use the button's height to determine the curve size
            int radius = Height;

            // Create the left curved end
            path.AddArc(0, 0, radius, Height, 90, 180);

            // Create the right curved end
            path.AddArc(Width - radius, 0, radius, Height, 270, 180);

            // Close the shape by connecting both ends
            path.CloseFigure();

            // Return the completed capsule shape
            return path;
        }
    }
}
