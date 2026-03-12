using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using RestaurantManagementSystem.Models;
using RestaurantManagementSystem.Models.Enums;
using RestaurantManagementSystem.Models.Entities;

namespace RestaurantManagementSystem.Services
{
	public class TableService
	{
		private readonly ApplicationDbContext _db;

		public TableService()
		{
			_db = new ApplicationDbContext();
		}

		// Lấy toàn bộ danh sách bàn (Dành cho trang quản trị Admin)
		public IEnumerable<Table> GetAllTables()
		{
			return _db.Tables.ToList();
		}

		// Lấy các bàn đang trạng thái hoạt động (Dành cho khách hàng lúc đặt bàn)
		public IEnumerable<Table> GetAvailableTables()
		{
			return _db.Tables.Where(t => t.IsActive).ToList();
		}

		// Lấy thông tin chi tiết của 1 bàn cụ thể
		public Table GetTableById(int id)
		{
			return _db.Tables.Find(id);
		}

		// Thêm bàn mới vào hệ thống
		public void AddTable(Table table)
		{
			table.CreatedAt = DateTime.Now;
			table.IsActive = true; 
			_db.Tables.Add(table);
			_db.SaveChanges();
		}

		// Cập nhật thông tin bàn (sức chứa, vị trí, trạng thái...)
		public void UpdateTable(Table table)
		{
			table.UpdatedAt = DateTime.Now;
			_db.Entry(table).State = EntityState.Modified;

			_db.Entry(table).Property(x => x.CreatedAt).IsModified = false;

			_db.SaveChanges();
		}
	}
}