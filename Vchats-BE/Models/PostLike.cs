using Amazon.DynamoDBv2.DataModel;

namespace Vchats_BE.Models
{
    [DynamoDBTable("PostLikes")]
    public class PostLike
    {
        [DynamoDBHashKey("PostId")]
        public string PostId { get; set; }

        [DynamoDBRangeKey("UserId")]
        public int UserId { get; set; }

        [DynamoDBProperty("CreatedAt")]
        public long CreatedAt { get; set; }

        public PostLike()
        {
            CreatedAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        }
    }
}