namespace Schuldenbuch.Core.DTOs.PersonDtos;



public class PersonListItemDto
{
    public int Id { get; set; }
	public string Name{get; set;}
	public string Street { get; set; }
	public string ZipCode {get; set;}
	public string City {get; set;}
	public decimal Amount { get; set; }
}
