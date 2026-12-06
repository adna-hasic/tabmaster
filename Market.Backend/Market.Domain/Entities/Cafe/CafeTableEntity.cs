using Market.Domain.Common;
using System;
using System.Collections.Generic;
using System.Text;
using System.Security.Cryptography;

namespace Market.Domain.Entities.Cafe
{
    public class CafeTableEntity : BaseEntity
    {
        public int TableNumber { get; set; }
        public bool IsEnabled { get; set; } = true;
        public string TableToken { get; private set; } = RandomNumberGenerator.GetHexString(64);
    }
}
