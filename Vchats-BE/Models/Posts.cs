using Amazon.DynamoDBv2.DataModel;

[DynamoDBTable("PostDB")]
public class Posts
{
    [DynamoDBHashKey("UserId")]
    public int UserId { get; set; }

    [DynamoDBRangeKey("PostId")]
    public string PostId { get; set; }

    [DynamoDBProperty("CreatedAt")]
    [DynamoDBGlobalSecondaryIndexRangeKey("FeedIndex")]
    public long CreatedAt { get; set; }

    [DynamoDBProperty("FeedPartition")]
    [DynamoDBGlobalSecondaryIndexHashKey("FeedIndex")]
    public string FeedPartition { get; set; } = "FEED";

    [DynamoDBProperty("Content")]
    public string? Content { get; set; }

    [DynamoDBProperty("MediaUrl")]
    public string? MediaUrl { get; set; }

    [DynamoDBProperty("LikeCount")]
    public int LikeCount { get; set; }

    [DynamoDBProperty("CommentCount")]
    public int CommentCount { get; set; }

    [DynamoDBIgnore]
    public string? UserName { get; set; }

    [DynamoDBIgnore]
    public string? UserAvatar { get; set; }

    public Posts()
    {
        PostId = Guid.NewGuid().ToString();
        CreatedAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        FeedPartition = "FEED"; // ⬅️ Cố định
        LikeCount = 0;
        CommentCount = 0;
    }
}