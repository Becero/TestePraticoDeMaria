using System;

namespace DeMaria.OsManager.Entities
{
    public class Customer
    {
        public int Id { get; set; }
        public string Nome { get; set; }
        public string Documento { get; set; }
        public CustomerType Tipo { get; set; }
        public string Email { get; set; }
        public string Telefone { get; set; }
        public DateTime DataCadastro { get; set; }
        public bool Ativo { get; set; }
    }
}
