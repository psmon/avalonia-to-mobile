using System.Collections.Generic;
using IosApp1.Samples;

namespace IosApp1.ViewModels;

public partial class HomeViewModel : ViewModelBase
{
    public IReadOnlyList<SampleItem> Samples => SampleCatalog.All;
}
