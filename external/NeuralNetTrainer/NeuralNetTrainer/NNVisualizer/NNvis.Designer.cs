namespace NeuralNetTrainer.NNVisualizer
{
	partial class NNvis
	{
		/// <summary>
		/// Required designer variable.
		/// </summary>
		private System.ComponentModel.IContainer components = null;

		/// <summary>
		/// Clean up any resources being used.
		/// </summary>
		/// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
		protected override void Dispose(bool disposing)
		{
			if (disposing && (components != null))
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
			this.tableLayoutPanel1 = new System.Windows.Forms.TableLayoutPanel();
			this.lower_pictureBox = new System.Windows.Forms.PictureBox();
			this.middle_pictureBox = new System.Windows.Forms.PictureBox();
			this.right_panel = new System.Windows.Forms.Panel();
			this.upper_pictureBox = new System.Windows.Forms.PictureBox();
			this.tableLayoutPanel1.SuspendLayout();
			((System.ComponentModel.ISupportInitialize)(this.lower_pictureBox)).BeginInit();
			((System.ComponentModel.ISupportInitialize)(this.middle_pictureBox)).BeginInit();
			((System.ComponentModel.ISupportInitialize)(this.upper_pictureBox)).BeginInit();
			this.SuspendLayout();
			// 
			// tableLayoutPanel1
			// 
			this.tableLayoutPanel1.ColumnCount = 2;
			this.tableLayoutPanel1.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 70.09867F));
			this.tableLayoutPanel1.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 29.90133F));
			this.tableLayoutPanel1.Controls.Add(this.lower_pictureBox, 0, 2);
			this.tableLayoutPanel1.Controls.Add(this.middle_pictureBox, 0, 1);
			this.tableLayoutPanel1.Controls.Add(this.right_panel, 1, 0);
			this.tableLayoutPanel1.Controls.Add(this.upper_pictureBox, 0, 0);
			this.tableLayoutPanel1.Dock = System.Windows.Forms.DockStyle.Fill;
			this.tableLayoutPanel1.Location = new System.Drawing.Point(0, 0);
			this.tableLayoutPanel1.Name = "tableLayoutPanel1";
			this.tableLayoutPanel1.RowCount = 3;
			this.tableLayoutPanel1.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 33.33333F));
			this.tableLayoutPanel1.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 33.33333F));
			this.tableLayoutPanel1.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 33.33333F));
			this.tableLayoutPanel1.Size = new System.Drawing.Size(801, 926);
			this.tableLayoutPanel1.TabIndex = 1;
			// 
			// lower_pictureBox
			// 
			this.lower_pictureBox.Dock = System.Windows.Forms.DockStyle.Fill;
			this.lower_pictureBox.Location = new System.Drawing.Point(3, 619);
			this.lower_pictureBox.Name = "lower_pictureBox";
			this.lower_pictureBox.Size = new System.Drawing.Size(555, 304);
			this.lower_pictureBox.TabIndex = 3;
			this.lower_pictureBox.TabStop = false;
			this.lower_pictureBox.MouseClick += new System.Windows.Forms.MouseEventHandler(this.handle_MouseClick);
			// 
			// middle_pictureBox
			// 
			this.middle_pictureBox.Dock = System.Windows.Forms.DockStyle.Fill;
			this.middle_pictureBox.Location = new System.Drawing.Point(3, 311);
			this.middle_pictureBox.Name = "middle_pictureBox";
			this.middle_pictureBox.Size = new System.Drawing.Size(555, 302);
			this.middle_pictureBox.TabIndex = 2;
			this.middle_pictureBox.TabStop = false;
			this.middle_pictureBox.MouseClick += new System.Windows.Forms.MouseEventHandler(this.handle_MouseClick);
			// 
			// right_panel
			// 
			this.right_panel.Dock = System.Windows.Forms.DockStyle.Fill;
			this.right_panel.Location = new System.Drawing.Point(564, 3);
			this.right_panel.Name = "right_panel";
			this.tableLayoutPanel1.SetRowSpan(this.right_panel, 3);
			this.right_panel.Size = new System.Drawing.Size(234, 920);
			this.right_panel.TabIndex = 0;
			// 
			// upper_pictureBox
			// 
			this.upper_pictureBox.Dock = System.Windows.Forms.DockStyle.Fill;
			this.upper_pictureBox.Location = new System.Drawing.Point(3, 3);
			this.upper_pictureBox.Name = "upper_pictureBox";
			this.upper_pictureBox.Size = new System.Drawing.Size(555, 302);
			this.upper_pictureBox.TabIndex = 1;
			this.upper_pictureBox.TabStop = false;
			this.upper_pictureBox.MouseClick += new System.Windows.Forms.MouseEventHandler(this.handle_MouseClick);
			// 
			// NNvis
			// 
			this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
			this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
			this.ClientSize = new System.Drawing.Size(801, 926);
			this.Controls.Add(this.tableLayoutPanel1);
			this.Name = "NNvis";
			this.Text = "NNvis";
			this.ResizeEnd += new System.EventHandler(this.NNvis_ResizeEnd);
			this.tableLayoutPanel1.ResumeLayout(false);
			((System.ComponentModel.ISupportInitialize)(this.lower_pictureBox)).EndInit();
			((System.ComponentModel.ISupportInitialize)(this.middle_pictureBox)).EndInit();
			((System.ComponentModel.ISupportInitialize)(this.upper_pictureBox)).EndInit();
			this.ResumeLayout(false);

		}

		#endregion

		private System.Windows.Forms.TableLayoutPanel tableLayoutPanel1;
		private System.Windows.Forms.Panel right_panel;
		private System.Windows.Forms.PictureBox lower_pictureBox;
		private System.Windows.Forms.PictureBox middle_pictureBox;
		private System.Windows.Forms.PictureBox upper_pictureBox;
	}
}