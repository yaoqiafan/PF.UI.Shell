using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using PF.UI.Controls;

namespace PF.UI.Views.Demos
{
    /// <summary>演示页目录跳转：把某一节的顶部准确滚到可见区域顶端。</summary>
    internal static class DemoTocNavigator
    {
        /// <param name="scroll">页面的滚动容器。</param>
        /// <param name="sections">按页面顺序排列的各节。</param>
        /// <param name="target">要跳转到的一节。</param>
        /// <param name="topGap">顶部留的空隙。</param>
        public static void ScrollTo(System.Windows.Controls.ScrollViewer scroll, IEnumerable<FrameworkElement> sections,
            FrameworkElement target, double topGap = 8)
        {
            // 目标和它上面的章节先建好，否则之后高度变化会把目标推走
            foreach (var section in sections)
            {
                LoadDeferred(section);
                if (ReferenceEquals(section, target)) break;
            }

            scroll.UpdateLayout();
            if (scroll.Content is not Visual content || !content.IsAncestorOf(target)) return;

            // 用绝对位置，不用 BringIntoView：目标已经部分可见时它不会滚到顶部
            var top = target.TransformToAncestor(content).Transform(new Point(0, 0)).Y;
            if (scroll.Content is FrameworkElement root) top += root.Margin.Top;
            scroll.ScrollToVerticalOffset(top - topGap);
            scroll.UpdateLayout();
        }

        /// <summary>立即构建一节里所有按需加载的内容，包括嵌套的。</summary>
        private static void LoadDeferred(FrameworkElement section)
        {
            while (true)
            {
                var pending = new List<DeferredContent>();
                Collect(section, pending);
                if (pending.Count == 0) return;
                foreach (var item in pending) item.LoadNow();
                section.UpdateLayout();
            }
        }

        private static void Collect(DependencyObject parent, List<DeferredContent> pending)
        {
            for (var i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
            {
                var child = VisualTreeHelper.GetChild(parent, i);
                if (child is DeferredContent { IsContentLoaded: false } item) pending.Add(item);
                else Collect(child, pending);
            }
        }
    }
}
