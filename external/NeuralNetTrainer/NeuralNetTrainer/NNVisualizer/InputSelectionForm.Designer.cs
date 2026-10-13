namespace NeuralNetTrainer.NNVisualizer
{
	partial class InputSelectionForm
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
			this.components = new System.ComponentModel.Container();
			this.label1 = new System.Windows.Forms.Label();
			this.label2 = new System.Windows.Forms.Label();
			this.label3 = new System.Windows.Forms.Label();
			this.label4 = new System.Windows.Forms.Label();
			this.selectFile_button = new System.Windows.Forms.Button();
			this.selectedFilePath_textBox = new System.Windows.Forms.TextBox();
			this.label5 = new System.Windows.Forms.Label();
			this.label6 = new System.Windows.Forms.Label();
			this.columnsCount_textBox = new System.Windows.Forms.TextBox();
			this.rowsCount_textBox = new System.Windows.Forms.TextBox();
			this.TabColSep_checkBox = new System.Windows.Forms.CheckBox();
			this.SemicolColSep_checkBox = new System.Windows.Forms.CheckBox();
			this.CommaColSep_checkBox = new System.Windows.Forms.CheckBox();
			this.NewLineRowSep_checkBox = new System.Windows.Forms.CheckBox();
			this.columnsToTake_textBox = new System.Windows.Forms.TextBox();
			this.label7 = new System.Windows.Forms.Label();
			this.inputShape_textBox = new System.Windows.Forms.TextBox();
			this.toolTip1 = new System.Windows.Forms.ToolTip(this.components);
			this.done_button = new System.Windows.Forms.Button();
			this.openFileDialog1 = new System.Windows.Forms.OpenFileDialog();
			this.label8 = new System.Windows.Forms.Label();
			this.selectedRow_textBox = new System.Windows.Forms.TextBox();
			this.SuspendLayout();
			// 
			// label1
			// 
			this.label1.AutoSize = true;
			this.label1.Location = new System.Drawing.Point(12, 9);
			this.label1.Name = "label1";
			this.label1.Size = new System.Drawing.Size(79, 13);
			this.label1.TabIndex = 0;
			this.label1.Text = "CSV / TSV file:";
			// 
			// label2
			// 
			this.label2.AutoSize = true;
			this.label2.Location = new System.Drawing.Point(12, 69);
			this.label2.Name = "label2";
			this.label2.Size = new System.Drawing.Size(79, 13);
			this.label2.TabIndex = 1;
			this.label2.Text = "Row separator:";
			// 
			// label3
			// 
			this.label3.AutoSize = true;
			this.label3.Location = new System.Drawing.Point(12, 39);
			this.label3.Name = "label3";
			this.label3.Size = new System.Drawing.Size(92, 13);
			this.label3.TabIndex = 2;
			this.label3.Text = "Column separator:";
			// 
			// label4
			// 
			this.label4.AutoSize = true;
			this.label4.Location = new System.Drawing.Point(12, 128);
			this.label4.Name = "label4";
			this.label4.Size = new System.Drawing.Size(86, 13);
			this.label4.TabIndex = 3;
			this.label4.Text = "Columns to take:";
			// 
			// selectFile_button
			// 
			this.selectFile_button.Location = new System.Drawing.Point(106, 4);
			this.selectFile_button.Name = "selectFile_button";
			this.selectFile_button.Size = new System.Drawing.Size(75, 23);
			this.selectFile_button.TabIndex = 4;
			this.selectFile_button.Text = "Select";
			this.selectFile_button.UseVisualStyleBackColor = true;
			this.selectFile_button.Click += new System.EventHandler(this.selectFile_button_Click);
			// 
			// selectedFilePath_textBox
			// 
			this.selectedFilePath_textBox.Enabled = false;
			this.selectedFilePath_textBox.Location = new System.Drawing.Point(187, 6);
			this.selectedFilePath_textBox.Name = "selectedFilePath_textBox";
			this.selectedFilePath_textBox.Size = new System.Drawing.Size(369, 20);
			this.selectedFilePath_textBox.TabIndex = 5;
			// 
			// label5
			// 
			this.label5.AutoSize = true;
			this.label5.Location = new System.Drawing.Point(562, 9);
			this.label5.Name = "label5";
			this.label5.Size = new System.Drawing.Size(67, 13);
			this.label5.TabIndex = 6;
			this.label5.Text = "Rows count:";
			// 
			// label6
			// 
			this.label6.AutoSize = true;
			this.label6.Location = new System.Drawing.Point(562, 39);
			this.label6.Name = "label6";
			this.label6.Size = new System.Drawing.Size(80, 13);
			this.label6.TabIndex = 7;
			this.label6.Text = "Columns count:";
			// 
			// columnsCount_textBox
			// 
			this.columnsCount_textBox.Enabled = false;
			this.columnsCount_textBox.Location = new System.Drawing.Point(648, 36);
			this.columnsCount_textBox.Name = "columnsCount_textBox";
			this.columnsCount_textBox.Size = new System.Drawing.Size(89, 20);
			this.columnsCount_textBox.TabIndex = 8;
			// 
			// rowsCount_textBox
			// 
			this.rowsCount_textBox.Enabled = false;
			this.rowsCount_textBox.Location = new System.Drawing.Point(648, 6);
			this.rowsCount_textBox.Name = "rowsCount_textBox";
			this.rowsCount_textBox.Size = new System.Drawing.Size(89, 20);
			this.rowsCount_textBox.TabIndex = 9;
			// 
			// TabColSep_checkBox
			// 
			this.TabColSep_checkBox.AutoSize = true;
			this.TabColSep_checkBox.Checked = true;
			this.TabColSep_checkBox.CheckState = System.Windows.Forms.CheckState.Checked;
			this.TabColSep_checkBox.Location = new System.Drawing.Point(106, 38);
			this.TabColSep_checkBox.Name = "TabColSep_checkBox";
			this.TabColSep_checkBox.Size = new System.Drawing.Size(64, 17);
			this.TabColSep_checkBox.TabIndex = 10;
			this.TabColSep_checkBox.Text = "\\t (TAB)";
			this.TabColSep_checkBox.UseVisualStyleBackColor = true;
			this.TabColSep_checkBox.CheckedChanged += new System.EventHandler(this.TabColSep_checkBox_CheckedChanged);
			// 
			// SemicolColSep_checkBox
			// 
			this.SemicolColSep_checkBox.AutoSize = true;
			this.SemicolColSep_checkBox.Location = new System.Drawing.Point(180, 38);
			this.SemicolColSep_checkBox.Name = "SemicolColSep_checkBox";
			this.SemicolColSep_checkBox.Size = new System.Drawing.Size(85, 17);
			this.SemicolColSep_checkBox.TabIndex = 11;
			this.SemicolColSep_checkBox.Text = "; (semicolon)";
			this.SemicolColSep_checkBox.UseVisualStyleBackColor = true;
			this.SemicolColSep_checkBox.CheckedChanged += new System.EventHandler(this.SemicolColSep_checkBox_CheckedChanged);
			// 
			// CommaColSep_checkBox
			// 
			this.CommaColSep_checkBox.AutoSize = true;
			this.CommaColSep_checkBox.Location = new System.Drawing.Point(271, 38);
			this.CommaColSep_checkBox.Name = "CommaColSep_checkBox";
			this.CommaColSep_checkBox.Size = new System.Drawing.Size(72, 17);
			this.CommaColSep_checkBox.TabIndex = 12;
			this.CommaColSep_checkBox.Text = ", (comma)";
			this.CommaColSep_checkBox.UseVisualStyleBackColor = true;
			this.CommaColSep_checkBox.CheckedChanged += new System.EventHandler(this.CommaColSep_checkBox_CheckedChanged);
			// 
			// NewLineRowSep_checkBox
			// 
			this.NewLineRowSep_checkBox.AutoSize = true;
			this.NewLineRowSep_checkBox.Checked = true;
			this.NewLineRowSep_checkBox.CheckState = System.Windows.Forms.CheckState.Checked;
			this.NewLineRowSep_checkBox.Location = new System.Drawing.Point(106, 68);
			this.NewLineRowSep_checkBox.Name = "NewLineRowSep_checkBox";
			this.NewLineRowSep_checkBox.Size = new System.Drawing.Size(88, 17);
			this.NewLineRowSep_checkBox.TabIndex = 13;
			this.NewLineRowSep_checkBox.Text = "\\n (NewLine)";
			this.NewLineRowSep_checkBox.UseVisualStyleBackColor = true;
			// 
			// columnsToTake_textBox
			// 
			this.columnsToTake_textBox.Location = new System.Drawing.Point(106, 125);
			this.columnsToTake_textBox.Name = "columnsToTake_textBox";
			this.columnsToTake_textBox.Size = new System.Drawing.Size(369, 20);
			this.columnsToTake_textBox.TabIndex = 14;
			this.columnsToTake_textBox.Text = "0-";
			// 
			// label7
			// 
			this.label7.AutoSize = true;
			this.label7.Location = new System.Drawing.Point(12, 158);
			this.label7.Name = "label7";
			this.label7.Size = new System.Drawing.Size(66, 13);
			this.label7.TabIndex = 15;
			this.label7.Text = "Input shape:";
			// 
			// inputShape_textBox
			// 
			this.inputShape_textBox.Location = new System.Drawing.Point(106, 158);
			this.inputShape_textBox.Name = "inputShape_textBox";
			this.inputShape_textBox.Size = new System.Drawing.Size(369, 20);
			this.inputShape_textBox.TabIndex = 16;
			this.inputShape_textBox.Text = "150 250";
			// 
			// toolTip1
			// 
			this.toolTip1.ToolTipTitle = "fsdfsdfsdf";
			// 
			// done_button
			// 
			this.done_button.Location = new System.Drawing.Point(587, 158);
			this.done_button.Name = "done_button";
			this.done_button.Size = new System.Drawing.Size(191, 53);
			this.done_button.TabIndex = 17;
			this.done_button.Text = "DONE";
			this.done_button.UseVisualStyleBackColor = true;
			this.done_button.Click += new System.EventHandler(this.done_button_Click);
			// 
			// openFileDialog1
			// 
			this.openFileDialog1.DefaultExt = "tsv";
			this.openFileDialog1.FileName = "openFileDialog1";
			this.openFileDialog1.Filter = "Tsv files|*.tsv|CSV files|*.csv|All|*.*";
			this.openFileDialog1.InitialDirectory = ".";
			this.openFileDialog1.FileOk += new System.ComponentModel.CancelEventHandler(this.openFileDialog1_FileOk);
			// 
			// label8
			// 
			this.label8.AutoSize = true;
			this.label8.Location = new System.Drawing.Point(12, 98);
			this.label8.Name = "label8";
			this.label8.Size = new System.Drawing.Size(60, 13);
			this.label8.TabIndex = 18;
			this.label8.Text = "Row index:";
			// 
			// selectedRow_textBox
			// 
			this.selectedRow_textBox.Location = new System.Drawing.Point(106, 95);
			this.selectedRow_textBox.Name = "selectedRow_textBox";
			this.selectedRow_textBox.Size = new System.Drawing.Size(75, 20);
			this.selectedRow_textBox.TabIndex = 19;
			this.selectedRow_textBox.Text = "0";
			// 
			// InputSelectionForm
			// 
			this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
			this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
			this.ClientSize = new System.Drawing.Size(790, 223);
			this.Controls.Add(this.selectedRow_textBox);
			this.Controls.Add(this.label8);
			this.Controls.Add(this.done_button);
			this.Controls.Add(this.inputShape_textBox);
			this.Controls.Add(this.label7);
			this.Controls.Add(this.columnsToTake_textBox);
			this.Controls.Add(this.NewLineRowSep_checkBox);
			this.Controls.Add(this.CommaColSep_checkBox);
			this.Controls.Add(this.SemicolColSep_checkBox);
			this.Controls.Add(this.TabColSep_checkBox);
			this.Controls.Add(this.rowsCount_textBox);
			this.Controls.Add(this.columnsCount_textBox);
			this.Controls.Add(this.label6);
			this.Controls.Add(this.label5);
			this.Controls.Add(this.selectedFilePath_textBox);
			this.Controls.Add(this.selectFile_button);
			this.Controls.Add(this.label4);
			this.Controls.Add(this.label3);
			this.Controls.Add(this.label2);
			this.Controls.Add(this.label1);
			this.Name = "InputSelectionForm";
			this.Text = "InputSelectionForm";
			this.ResumeLayout(false);
			this.PerformLayout();

		}

		#endregion

		private System.Windows.Forms.Label label1;
		private System.Windows.Forms.Label label2;
		private System.Windows.Forms.Label label3;
		private System.Windows.Forms.Label label4;
		private System.Windows.Forms.Button selectFile_button;
		private System.Windows.Forms.TextBox selectedFilePath_textBox;
		private System.Windows.Forms.Label label5;
		private System.Windows.Forms.Label label6;
		private System.Windows.Forms.TextBox columnsCount_textBox;
		private System.Windows.Forms.TextBox rowsCount_textBox;
		private System.Windows.Forms.CheckBox TabColSep_checkBox;
		private System.Windows.Forms.CheckBox SemicolColSep_checkBox;
		private System.Windows.Forms.CheckBox CommaColSep_checkBox;
		private System.Windows.Forms.CheckBox NewLineRowSep_checkBox;
		private System.Windows.Forms.TextBox columnsToTake_textBox;
		private System.Windows.Forms.Label label7;
		private System.Windows.Forms.TextBox inputShape_textBox;
		private System.Windows.Forms.ToolTip toolTip1;
		private System.Windows.Forms.Button done_button;
		private System.Windows.Forms.OpenFileDialog openFileDialog1;
		private System.Windows.Forms.Label label8;
		private System.Windows.Forms.TextBox selectedRow_textBox;
	}
}