using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace NeuralNetTrainer.NNVisualizer
{
	public partial class InputSelectionForm : Form
	{
		protected string selectedFilePath;
		protected char[] separators;
		protected int columnsCount;
		public float[] selectedData { get; protected set; }
		public int[] inputShape { get; protected set; }

		protected string settingsFilePath = "settings.txt";
		
		protected void setSeparators()
		{
			List<char> seps = new List<char>();
			if (CommaColSep_checkBox.Checked)
				seps.Add(',');
			if (SemicolColSep_checkBox.Checked)
				seps.Add(';');
			if (TabColSep_checkBox.Checked)
				seps.Add('\t');
			separators = seps.ToArray();
		}

		public InputSelectionForm()
		{
			InitializeComponent();
			setTooltips();
			setSeparators();
			loadSettings();
		}

		/// <summary>
		/// Saves the current values of input fields so that in the next run, those values will be used as defaults
		/// </summary>
		protected void saveSettings()
		{
			List<(string key, string val)> settings = new List<(string key, string val)>();
			settings.Add(("selectedFilePath_textBox", this.selectedFilePath_textBox.Text));
			settings.Add(("columnsToTake_textBox", columnsToTake_textBox.Text));
			settings.Add(("inputShape_textBox", inputShape_textBox.Text));
			System.IO.File.WriteAllLines(settingsFilePath, settings.Select(s => s.key + "\t" + s.val));
		}

		/// <summary>
		/// Fills the input fields with previously saved values.
		/// </summary>
		protected void loadSettings()
		{
			if (!System.IO.File.Exists(settingsFilePath))
				return;
			var lines = System.IO.File.ReadAllLines(settingsFilePath);
			var values = lines.ToDictionary(l => l.Split('\t').First(), l => l.Split('\t').Last());
			columnsToTake_textBox.Text = values["columnsToTake_textBox"];
			inputShape_textBox.Text = values["inputShape_textBox"];
			setSelectedFilePath(values["selectedFilePath_textBox"]);
		}

		void setSelectedFilePath(string path)
		{
			this.selectedFilePath = path;
			selectedFilePath_textBox.Text = path;

			if (!System.IO.File.Exists(path))
				return;

			
			var lines = System.IO.File.ReadAllLines(path);
			rowsCount_textBox.Text = lines.Count().ToString();

			var firstLine = lines.First();
			var splitted = firstLine.Split(separators);
			columnsCount = splitted.Length;

			columnsCount_textBox.Text = columnsCount.ToString();
			
		}

		protected void setTooltips()
		{
			toolTip1.SetToolTip(columnsToTake_textBox, "Columns to take to generate the sample. Use hyphen (-) to specify range. Columns indices are zero-based.");
			toolTip1.SetToolTip(inputShape_textBox, "Shape that the sample has. Leave blank for vector shape, or enter several numbers separated by space to describe size of each dimension");
		}

		private void openFileDialog1_FileOk(object sender, CancelEventArgs e)
		{
			setSelectedFilePath(openFileDialog1.FileName);
		}

		private void selectFile_button_Click(object sender, EventArgs e)
		{
			openFileDialog1.ShowDialog(this);
		}

		private void TabColSep_checkBox_CheckedChanged(object sender, EventArgs e)
		{
			setSeparators();
		}

		private void SemicolColSep_checkBox_CheckedChanged(object sender, EventArgs e)
		{
			setSeparators();
		}

		private void CommaColSep_checkBox_CheckedChanged(object sender, EventArgs e)
		{
			setSeparators();
		}

		private void done_button_Click(object sender, EventArgs e)
		{
			if (selectedFilePath == null)
				return;

			string selectedLine;
			using (var reader = new System.IO.StreamReader(selectedFilePath))
			{
				string line = reader.ReadLine();
				int lineNumber = 0;
				int desiredLine = int.Parse(selectedRow_textBox.Text);
				while (lineNumber < desiredLine)
				{
					line = reader.ReadLine();
					lineNumber++;
				}
				selectedLine = line;
			}

			string columnMask = columnsToTake_textBox.Text;
			var splitted = columnMask.Split(new string[] { "-" }, StringSplitOptions.RemoveEmptyEntries);
			int start = int.Parse(splitted[0]);
			int end = columnsCount;
			if (splitted.Length > 1)
				end = int.Parse(splitted[1]);
			int itemsToTake = end - start;
			selectedData = selectedLine.Split(separators).Skip(start).Take(itemsToTake).Select(s => float.Parse(s)).ToArray();
			if (inputShape_textBox.Text == "")
				this.inputShape = new int[] { itemsToTake };
			else
				this.inputShape = inputShape_textBox.Text.Split(' ').Select(q => int.Parse(q)).ToArray();
			saveSettings();
			this.Close();
		}
	}
}
