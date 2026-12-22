/************************************************************************

   AvalonDock

   Copyright (C) 2007-2013 Xceed Software Inc.

   This program is provided to you under the terms of the New BSD
   License (BSD) as published at http://avalondock.codeplex.com/license 

   For more features, controls, and fast professional support,
   pick up AvalonDock in Extended WPF Toolkit Plus at http://xceed.com/wpf_toolkit

   Stay informed: follow @datagrid on Twitter or Like facebook.com/datagrids

  **********************************************************************/

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows.Threading;
using Xceed.Wpf.AvalonDock.Layout;

namespace Xceed.Wpf.AvalonDock.Controls
{
    class AutoHideWindowManager
    {
        DockingManager _manager;

        internal AutoHideWindowManager(DockingManager manager)
        {
            _manager = manager;
            SetupCloseTimer();
        }


        static readonly TimeSpan DefaultCloseInterval = TimeSpan.FromMilliseconds(1500);

        WeakReference _currentAutohiddenAnchor = null;
        WeakReference _pendingAnchor = null;
        TimeSpan _pendingDuration;

        public void ShowAutoHideWindow(LayoutAnchorControl anchor)
        {
          if( _currentAutohiddenAnchor.GetValueOrDefault<LayoutAnchorControl>() != anchor )
          {
            StopCloseTimer();
            _currentAutohiddenAnchor = new WeakReference( anchor );
            _manager.AutoHideWindow.Show( anchor );
            _closeTimer.Interval = DefaultCloseInterval;
            StartCloseTimer();
          }
        }

        /// <summary>
        /// Shows the window without activating it and keeps it open for the given time (counted from the last call).
        /// If the user is working in another auto hide window, waits until that one is closed.
        /// </summary>
        public void ShowAutoHideWindow(LayoutAnchorControl anchor, TimeSpan duration)
        {
            if (_currentAutohiddenAnchor.GetValueOrDefault<LayoutAnchorControl>() != anchor &&
                _manager.AutoHideWindow.IsInUse)
            {
                _pendingAnchor = new WeakReference(anchor);
                _pendingDuration = duration;
                return;
            }

            _pendingAnchor = null;
            ShowAutoHideWindow(anchor);
            _closeTimer.Stop();
            _closeTimer.Interval = duration;
            _closeTimer.Start();
        }

        void ShowPendingWindow()
        {
            var anchor = _pendingAnchor.GetValueOrDefault<LayoutAnchorControl>();
            _pendingAnchor = null;
            if (anchor != null && anchor.Model.Root != null && ((LayoutAnchorable)anchor.Model).IsAutoHidden)
                ShowAutoHideWindow(anchor, _pendingDuration);
        }

        public void HideAutoWindow(LayoutAnchorControl anchor = null)
        {
            if (anchor == null ||
                anchor == _currentAutohiddenAnchor.GetValueOrDefault<LayoutAnchorControl>())
            {
                StopCloseTimer();
            }
            else
                System.Diagnostics.Debug.Assert(false);
        }

        DispatcherTimer _closeTimer = null;
        void SetupCloseTimer()
        {
            _closeTimer = new DispatcherTimer(DispatcherPriority.Background);
            _closeTimer.Interval = DefaultCloseInterval;
            _closeTimer.Tick += (s, e) =>
            {
                if (_manager.AutoHideWindow.IsWin32MouseOver ||
                    ((LayoutAnchorable)_manager.AutoHideWindow.Model).IsActive ||
                    _manager.AutoHideWindow.IsResizing)
                    return;

                StopCloseTimer();
                ShowPendingWindow();
            };
        }

        void StartCloseTimer()
        { 
            _closeTimer.Start();

        }

        void StopCloseTimer()
        {
            _closeTimer.Stop();
            _manager.AutoHideWindow.Hide();
            _currentAutohiddenAnchor = null;
        }
    }
}
