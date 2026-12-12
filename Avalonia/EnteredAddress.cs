using System.ComponentModel;
using System.Net.Mail;
using System.Runtime.CompilerServices;

namespace OptiRoute;
public class EnteredAddress : INotifyPropertyChanged
{
    private string _address = string.Empty;
    public string Address
    {
        get => _address;
        set
        {
            if (_address != value)
            {
                _address = value;
                DeliveryAddressError = string.Empty;
                hasError = false;
                OnPropertyChanged();
            }
        }
    }

    private bool _canRemove;
    public bool canRemove
    {
        get => _canRemove;
        set
        {
            if (_canRemove != value)
            {
                _canRemove = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(buttonColor));
            }
        }
    }

    private string _deliveryAddressError;
    public string DeliveryAddressError
    {
        get => _deliveryAddressError;
        set
        {
            if (_deliveryAddressError != value)
            {
                _deliveryAddressError = value;
                OnPropertyChanged();
            }
        }
    }

    private bool _hasError;
    public bool hasError
    {
        get => _hasError;
        set
        {
            if (_hasError != value)
            {
                _hasError = value;
                OnPropertyChanged();
            }
        }
    }

    public string buttonColor => canRemove ? "#F40000": "#484444";
    public event PropertyChangedEventHandler? PropertyChanged;

    public void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}