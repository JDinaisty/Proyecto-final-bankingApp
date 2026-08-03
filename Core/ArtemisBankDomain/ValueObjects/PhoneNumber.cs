using System.Text.RegularExpressions;

namespace Domain.ValueObjects
{
    public class PhoneNumber
    {
        public string Value { get; private set; }
        public string Error { get; private set; }

        // El constructor es privado para forzar el uso del método Factory
        private PhoneNumber(string value, string? error)
        {
            Value = value;
            Error = error;
        }

        /// <summary>
        /// Crea una instancia validada de un número telefónico de República Dominicana.
        /// Acepta formatos como: "8091234567", "829-123-4567", "(849) 123-4567".
        /// </summary>
        public static PhoneNumber Create(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("El teléfono es requerido.");

            // 1. Limpiamos el input eliminando espacios, guiones y paréntesis para procesar solo números puros
            string cleanNumber = Regex.Replace(value, @"[ \-\(\)]", "");

            // 2. Expresión regular para validar formato dominicano estricto:
            // Debe empezar obligatoriamente con 809, 829 u 849, y tener exactamente 10 dígitos numéricos en total.
            string patronRD = @"^(809|829|849)\d{7}$";

            if (!Regex.IsMatch(cleanNumber, patronRD))
            {
                return new PhoneNumber(cleanNumber, "Debe ingresar un número telefónico válido de República Dominicana (ej. 809-123-4567).");
            }
                

            // 3. formatear el número limpio para estandarizar cómo se guarda en la base de datos (ej. "809-123-4567")
            string formattedValue = $"{cleanNumber.Substring(0, 3)}-{cleanNumber.Substring(3, 3)}-{cleanNumber.Substring(6)}";

            return new PhoneNumber(formattedValue, "");
        }

        // Sobrescribimos ToString para que devuelva directamente el valor al imprimir el objeto
        public override string ToString() => Value;

        // Sobrescribimos Equals para asegurar igualdad por valor (característica clave de los Value Objects)
        public override bool Equals(object obj)
        {
            if (obj is PhoneNumber other)
                return Value == other.Value;
            return false;
        }

        public override int GetHashCode() => Value.GetHashCode();
    }
}
