using System;
using DeMaria.OsManager.Entities;
using DeMaria.OsManager.Infra;
using DeMaria.OsManager.Repositories;

namespace DeMaria.OsManager.Services
{
    public class CustomerService
    {
        private readonly CustomerRepository _repository;

        public CustomerService(CustomerRepository repository)
        {
            _repository = repository;
        }

        public PagedResult<Customer> Search(CustomerFilter filter)
        {
            return _repository.Search(filter);
        }

        public Customer GetById(int id)
        {
            return _repository.GetById(id);
        }

        public Customer[] GetActiveCustomers()
        {
            return _repository.GetActiveCustomers();
        }

        public int Save(Customer customer)
        {
            if (customer.Id == 0)
            {
                customer.DataCadastro = DateTime.Now;
            }

            CustomerRules.NormalizeAndValidate(customer);
            return _repository.Save(customer);
        }

        public void Delete(int id)
        {
            _repository.Delete(id);
        }
    }
}
