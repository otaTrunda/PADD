using System;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Threading;

namespace PADD.Visualizer.Controls
{
	/// <summary>
	/// Controls for stepping through a sequence of states: previous / play-pause / next buttons and a slider.
	/// </summary>
	public class StepperBar : DockPanel
	{
		readonly Slider slider;
		readonly Button playButton;
		readonly TextBlock label;
		readonly DispatcherTimer timer;
		int count;

		/// <summary>Raised when the current step changes.</summary>
		public event Action<int> StepChanged;

		/// <summary>Function returning a description of the given step, shown next to the slider.</summary>
		public Func<int, string> describeStep = i => "";

		public int Current => (int)slider.Value;

		public StepperBar(TimeSpan playInterval)
		{
			Margin = new Avalonia.Thickness(6);
			var prev = new Button() { Content = "◀", Margin = new Avalonia.Thickness(0, 0, 4, 0) };
			playButton = new Button() { Content = "Play", Width = 70, HorizontalContentAlignment = HorizontalAlignment.Center, Margin = new Avalonia.Thickness(0, 0, 4, 0) };
			var next = new Button() { Content = "▶", Margin = new Avalonia.Thickness(0, 0, 8, 0) };
			label = new TextBlock() { VerticalAlignment = VerticalAlignment.Center, Margin = new Avalonia.Thickness(8, 0, 0, 0), MinWidth = 220 };
			slider = new Slider() { Minimum = 0, Maximum = 0, IsSnapToTickEnabled = true, TickFrequency = 1, VerticalAlignment = VerticalAlignment.Center };

			foreach (var c in new Control[] { prev, playButton, next })
			{
				DockPanel.SetDock(c, Dock.Left);
				Children.Add(c);
			}
			DockPanel.SetDock(label, Dock.Right);
			Children.Add(label);
			Children.Add(slider);

			timer = new DispatcherTimer() { Interval = playInterval };
			timer.Tick += (s, e) =>
			{
				if (Current >= count - 1)
					stop();
				else
					slider.Value = Current + 1;
			};

			prev.Click += (s, e) => { stop(); slider.Value = Math.Max(0, Current - 1); };
			next.Click += (s, e) => { stop(); slider.Value = Math.Min(count - 1, Current + 1); };
			playButton.Click += (s, e) =>
			{
				if (timer.IsEnabled)
					stop();
				else
				{
					if (Current >= count - 1)
						slider.Value = 0;
					timer.Start();
					playButton.Content = "Pause";
				}
			};
			slider.PropertyChanged += (s, e) =>
			{
				if (e.Property == Slider.ValueProperty)
					onStepChanged();
			};
		}

		void stop()
		{
			timer.Stop();
			playButton.Content = "Play";
		}

		void onStepChanged()
		{
			label.Text = count == 0 ? "" : $"State {Current + 1} / {count}   {describeStep(Current)}";
			StepChanged?.Invoke(Current);
		}

		public void select(int index)
		{
			stop();
			slider.Value = Math.Clamp(index, 0, Math.Max(0, count - 1));
		}

		/// <summary>Sets the number of steps and moves to the first one.</summary>
		public void reset(int count)
		{
			stop();
			this.count = count;
			slider.Maximum = Math.Max(0, count - 1);
			slider.Value = 0;
			onStepChanged();
		}
	}
}
