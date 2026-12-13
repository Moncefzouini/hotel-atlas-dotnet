// ============================================================================================
//  Fichier      : Hotel.Admin/Views/PagerBar.xaml.cs
//  Responsable  : Houssam
//  Rôle         : Barre de pagination réutilisée sous chaque liste.
//  À retenir    : Boutons première/précédente/suivante/dernière + nombre de lignes par page.
// ============================================================================================
using System.Windows.Controls;

namespace Hotel.Admin.Views;

public partial class PagerBar : UserControl
{
    public PagerBar() => InitializeComponent();
}
