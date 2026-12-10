
using Community.VisualStudio.Toolkit;
using Microsoft.VisualStudio.Shell;
using Recoding.ClippyVSPackage.Advice;
using Recoding.ClippyVSPackage.Configurations;
using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace Recoding.ClippyVSPackage
{
    /// <summary>
    /// Interaction logic for SpriteContainer.xaml
    /// </summary>
    public partial class SpriteContainer : System.Windows.Window
    {
        /// <summary>
        /// The instance of Clippy, our hero
        /// </summary>
        private Clippy _clippy { get; set; }

        private Balloon _balloon = null;

        private double RelativeLeft { get; set; }

        private double RelativeTop { get; set; }

        private Advisor _advisor;
        private IdeSignals _signals;

        /// <summary>
        /// Writes the position to the settings once Clippy stops moving, not on every pixel of a drag
        /// </summary>
        private readonly DispatcherTimer _storePositionTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };

        /// <summary>
        /// Default ctor
        /// </summary>
        public SpriteContainer()
        {
            ThreadHelper.ThrowIfNotOnUIThread();

            InitializeComponent();

            this.Owner = Application.Current.MainWindow;
            this.Topmost = false;

            _storePositionTimer.Tick += (s, e) =>
            {
                _storePositionTimer.Stop();
                storeRelativeSpritePosition(RelativeTop, RelativeLeft);
            };

            #region Register event handlers

            RegisterToIdeEvents();

            Owner.LocationChanged += Owner_LocationChanged;
            Owner.StateChanged += Owner_StateOrSizeChanged;
            Owner.SizeChanged += Owner_StateOrSizeChanged;

            LocationChanged += SpriteContainer_LocationChanged;

            #endregion

            #region -- Restore Sprite postion --

            double? storedRelativeTop = null;
            double? storedRelativeLeft = null;

            double relativeTop = 0;
            double relativeLeft = 0;

            if (!double.IsNaN(PositionOptions.Instance.RelativeTop))
                storedRelativeTop = PositionOptions.Instance.RelativeTop;

            if (!double.IsNaN(PositionOptions.Instance.RelativeLeft))
                storedRelativeLeft = PositionOptions.Instance.RelativeLeft;

            if (!storedRelativeTop.HasValue || !storedRelativeLeft.HasValue)
            {
                recalculateSpritePosition(out relativeTop, out relativeLeft, true);
                storedRelativeTop = relativeTop;
                storedRelativeLeft = relativeLeft;

                this.RelativeLeft = relativeLeft;
                this.RelativeTop = relativeTop;

                storeRelativeSpritePosition(storedRelativeTop.Value, storedRelativeLeft.Value);
            }
            else
            {
                recalculateSpritePosition(out relativeTop, out relativeLeft);

                this.RelativeLeft = relativeLeft;
                this.RelativeTop = relativeTop;
            }

            double ownerTop = this.Owner.Top;
            double ownerLeft = this.Owner.Left;

            if (this.Owner.WindowState == WindowState.Maximized)
            {
                ownerTop = 0;
                ownerLeft = 0;
            }

            this.Top = ownerTop + storedRelativeTop.Value;
            this.Left = ownerLeft + storedRelativeLeft.Value;

            #endregion

            var values = Enum.GetValues(typeof(ClippyAnimation));

            //// TEMP: create a voice for each animation in the context menu
            //var pMenu = (ContextMenu)this.Resources["cmButton"];

            //foreach (ClippySingleAnimation val in values)
            //{
            //    var menuItem = new MenuItem()
            //    {
            //        Header = val.ToString(),
            //        Name = "cmd" + val.ToString()
            //    };
            //    menuItem.Click += cmdTestAnimation_Click;
            //    pMenu.Items.Add(menuItem);
            //}
            //// /TEMP

            _clippy = new Clippy((Canvas)FindName("ClippyCanvas"));
            _clippy.StartAnimation(ClippyAnimation.Idle1_1);

            // Initialize balloon window
            if (_balloon == null)
            {
                _balloon = new Balloon();
            }

            _advisor = new Advisor(_balloon, this);
            _signals = new IdeSignals(_advisor);
        }

        /// <summary>
        /// Clippy reacts to what happens in the IDE
        /// </summary>
        private void RegisterToIdeEvents()
        {
            VS.Events.DocumentEvents.Opened += path => Animate(ClippyAnimation.LookUp, false);
            VS.Events.DocumentEvents.Saved += _ => Animate(ClippyAnimation.Save);
            VS.Events.DocumentEvents.Closed += _ => Animate(ClippyAnimation.GestureDown);

            VS.Events.BuildEvents.SolutionBuildStarted += (s, e) => Animate(ClippyAnimation.Processing); // GetTechy
            VS.Events.BuildEvents.SolutionBuildDone += succeeded => Animate(succeeded ? ClippyAnimation.Congratulate : ClippyAnimation.Alert);

            VS.Events.ProjectItemsEvents.AfterAddProjectItems += _ => Animate(ClippyAnimation.Congratulate);
            VS.Events.ProjectItemsEvents.AfterRemoveProjectItems += _ => Animate(ClippyAnimation.EmptyTrash);
            VS.Events.ProjectItemsEvents.AfterRenameProjectItems += _ => Animate(ClippyAnimation.Writing);
        }

        /// <summary>
        /// IDE events can arrive on any thread, the animation lives on the UI one
        /// </summary>
        private void Animate(ClippyAnimation animation, bool restartIdle = true, Action then = null)
        {
            ThreadHelper.JoinableTaskFactory.RunAsync(async () =>
            {
                await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();

                _clippy.StartAnimation(animation, restartIdle);
                then?.Invoke();
            }).FileAndForget("ClippyVS/Animate");
        }

        #region -- Owner Event Handlers --

        private void Owner_StateOrSizeChanged(object sender, EventArgs e)
        {
            double relativeTop = 0;
            double relativeLeft = 0;

            recalculateSpritePosition(out relativeTop, out relativeLeft);
        }

        private void Owner_LocationChanged(object sender, EventArgs e)
        {
            // Detach the LocationChanged event of the Sprite Window to avoid recursing relative positions calculation... 
            // TODO: find a better approach
            this.LocationChanged -= SpriteContainer_LocationChanged;

            double ownerTop = this.Owner.Top;
            double ownerLeft = this.Owner.Left;

            if (this.Owner.WindowState == WindowState.Maximized)
            {
                ownerTop = 0;
                ownerLeft = 0;
            }

            this.Top = ownerTop + this.RelativeTop;
            this.Left = ownerLeft + this.RelativeLeft;

            // Reattach the location changed event for the Clippy Sprite Window
            this.LocationChanged += SpriteContainer_LocationChanged;
        }

        #endregion

        #region -- ClippyWindow Event Handlers --

        private void Window_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left)
                this.DragMove();
        }

        private void Grid_MouseRightButtonUp(object sender, MouseButtonEventArgs e)
        {
            ContextMenu cm = this.FindResource("cmButton") as ContextMenu;
            cm.PlacementTarget = sender as Button;
            cm.IsOpen = true;
        }

        private void cmdClose_Click(object sender, RoutedEventArgs e)
        {
            _clippy.StartAnimation(ClippyAnimation.GoodBye, true);

            ThreadHelper.JoinableTaskFactory.RunAsync(async () =>
            {
                // TODO: refactor this to be handled by an "animation ended" event.
                while (_clippy.IsAnimating)
                    await System.Threading.Tasks.Task.Delay(50);

                Owner.Focus();
                Close();
            }).FileAndForget("ClippyVS/Close");
        }

        private void cmdRandom_Click(object sender, RoutedEventArgs e)
        {
            Random rmd = new Random();
            int random_int = rmd.Next(0, _clippy.AllAnimations.Count);

            _clippy.StartAnimation(_clippy.AllAnimations[random_int]);
        }

        private void cmdTestAnimation_Click(object sender, RoutedEventArgs e)
        {
            ClippyAnimation animation = (ClippyAnimation)Enum.Parse(typeof(ClippyAnimation), (sender as MenuItem).Header.ToString());

            _clippy.StartAnimation(animation, true);
        }

        private void ClippySpriteContainer_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            try
            {
                e.Cancel = true;
                this.Hide();
            }
            catch (Exception ex)
            {
                Debug.Fail(ex.Message);
            }
        }

        private void ClippySpriteContainer_IsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if (this.IsVisible)
            {
                _clippy.StartAnimation(ClippyAnimation.Idle1_1, true);

                _balloon.Owner = this;
                _balloon.Topmost = false;
            }
        }

        private void SpriteContainer_LocationChanged(object sender, EventArgs e)
        {
            //System.Diagnostics.Debug.WriteLine(String.Format("Parent {0} {1}", this.Owner.Top, this.Owner.Left));
            //System.Diagnostics.Debug.WriteLine(String.Format("Child {0} {1}", this.Top, this.Left));

            if (_balloon.IsVisible)
                _balloon.HideBalloon();

            double relativeTop = this.Top;
            double relativeLeft = this.Left;

            recalculateSpritePosition(out relativeTop, out relativeLeft);

            this.RelativeLeft = relativeLeft;
            this.RelativeTop = relativeTop;

            // System.Diagnostics.Debug.WriteLine($"relativeTop {relativeTop} relativeLeft {relativeLeft}");

            // Restart the timer: the position is written when the movement stops
            _storePositionTimer.Stop();
            _storePositionTimer.Start();
        }

        /// <summary>
        /// TEMP: to test the balloons
        /// TODO: remove
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        protected void SpriteContainer_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            //if (balloon == null)
            //    balloon = new Balloon();

            //balloon.Owner = this;
            //balloon.Topmost = false;

            if (!_balloon.IsVisible)
                _balloon.ShowBalloon("Lorem ipsum dolor sit amet, consectetur adipiscing elit, sed do eiusmod tempor", this, new BalloonButton("Close", BalloonCommands.DoClose));
            else
                _balloon.HideBalloon();
        }

        #endregion

        private void recalculateSpritePosition(out double relativeTop, out double relativeLeft, bool getDefaultPositioning = false)
        {
            // Managing multi-screen scenarios
            var ownerScreen = System.Windows.Forms.Screen.FromHandle(new System.Windows.Interop.WindowInteropHelper(this.Owner).Handle);
            double leftBoundScreenCorrection = ownerScreen.Bounds.X;
            double topBoundScreenCorrection = ownerScreen.Bounds.Y;

            double ownerTop = this.Owner.Top;
            double ownerLeft = this.Owner.Left;

            if (this.Owner.WindowState == WindowState.Maximized)
            {
                ownerTop = 0 + topBoundScreenCorrection;
                ownerLeft = 0 + leftBoundScreenCorrection;
            }

            double ownerRight = this.Owner.ActualWidth + ownerLeft;
            double ownerBottom = this.Owner.ActualHeight + ownerTop;

            if (ownerTop > this.Top)
                this.Top = ownerTop;

            if (ownerLeft > this.Left)
                this.Left = ownerLeft;

            if (this.Left + this.ActualWidth > ownerRight)
                this.Left = ownerRight - this.ActualWidth;

            if (this.Top + this.ActualHeight > ownerBottom)
                this.Top = ownerBottom - this.ActualHeight;

            if (!getDefaultPositioning)
            {
                relativeTop = this.Top - ownerTop;
                relativeLeft = this.Left - ownerLeft;
            }
            else
            {
                relativeTop = ownerBottom - (Clippy.ClipHeight + 100);
                relativeLeft = ownerRight - (Clippy.ClipWidth + 100);
            }
        }

        private void storeRelativeSpritePosition(double relativeTop, double relativeLeft)
        {
            try
            {
                PositionOptions.Instance.RelativeTop = relativeTop;
                PositionOptions.Instance.RelativeLeft = relativeLeft;
                PositionOptions.Instance.Save();
            }
            catch (Exception ex)
            {
                Debug.WriteLine("ClippyVS: could not store the position: " + ex.Message);
            }
        }
    }
}
