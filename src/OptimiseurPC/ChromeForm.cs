using System.Drawing;
using System.Windows.Forms;

namespace OptimiseurPC;

internal class ChromeForm : Form
{
	public void SetMaxBounds(Rectangle r)
	{
		MaximizedBounds = r;
	}
}
